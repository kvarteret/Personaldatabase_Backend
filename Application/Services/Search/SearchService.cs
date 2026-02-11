#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data.Repositories.Personal;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Search;
using KvarteretBackend.Utils;
using Microsoft.Extensions.Logging;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Search
{
    public interface ISearchService
    {
        Task<List<Db.PersonalListItemModel>> GetSearchResults(AdvancedSearch query);
    }

    public class SearchService : ISearchService
    {
        private readonly IPersonalRepository _personalRepository;
        private readonly IHistorieRepository _historieRepository;
        private readonly IHistorieKursRepository _historieKursRepository;
        private readonly ILogger<SearchService> _logger;

        public SearchService(
            IPersonalRepository personalRepository,
            IHistorieRepository historieRepository,
            IHistorieKursRepository historieKursRepository,
            ILogger<SearchService> logger)
        {
            _personalRepository = personalRepository;
            _historieRepository = historieRepository;
            _historieKursRepository = historieKursRepository;
            _logger = logger;
        }

        public async Task<List<Db.PersonalListItemModel>> GetSearchResults(AdvancedSearch query)
        {
            _logger.LogInformation("Searching for personal with query: {@Query}", query);

            var initialPeople = await _personalRepository.SearchByBirthDateRange(query.fodselEtter, query.fodselFor);
            var ids = initialPeople.Select(x => x.id).ToHashSet();

            if (query.inkluderGrupper != null && query.inkluderGrupper.ids.Count > 0)
            {
                ids = await GetInkluderGrupperIds(query.inkluderGrupper, ids, onlyCurrent: false);
            }
            if (query.inkluderNaavaerendeGrupper != null && query.inkluderNaavaerendeGrupper.ids.Count > 0)
            {
                ids = await GetInkluderGrupperIds(query.inkluderNaavaerendeGrupper, ids, onlyCurrent: true);
            }
            if (query.ekskluderGrupper != null && query.ekskluderGrupper.ids.Count > 0)
            {
                ids = await GetEkskluderGrupperIds(query.ekskluderGrupper, ids, onlyCurrent: false);
            }
            if (query.ekskluderNaavaerendeGrupper != null && query.ekskluderNaavaerendeGrupper.ids.Count > 0)
            {
                ids = await GetEkskluderGrupperIds(query.ekskluderNaavaerendeGrupper, ids, onlyCurrent: true);
            }
            if (query.inkluderKurs != null && query.inkluderKurs.ids.Count > 0)
            {
                ids = await GetInkluderKursIds(query.inkluderKurs, ids);
            }
            if (query.ekskluderKurs != null && query.ekskluderKurs.ids.Count > 0)
            {
                ids = await GetEkskluderKursIds(query.ekskluderKurs, ids);
            }

            var idList = ids.ToList();
            var pingvinPoengResult = await _personalRepository.GetPingvinpoengSums(idList);
            var sisteSemesterResult = await _personalRepository.GetLastSemesterForPeople(idList);

            var pingvinPoeng = idList.ToDictionary(
                id => id,
                id => pingvinPoengResult.TryGetValue(id, out var value) ? value : 0);
            var sisteSemester = idList.ToDictionary(
                id => id,
                id => sisteSemesterResult.TryGetValue(id, out var value) ? value : 0);

            if (query.pingvinPoengUnder.HasValue)
            {
                ids.RemoveWhere(id => pingvinPoeng[id] >= query.pingvinPoengUnder);
            }
            if (query.pingvinPoengOver.HasValue)
            {
                ids.RemoveWhere(id => pingvinPoeng[id] <= query.pingvinPoengOver);
            }

            var people = await _personalRepository.GetByIds(ids);
            return people
                .OrderByDescending(x => x.id)
                .Select(x => new Db.PersonalListItemModel(
                    x.id,
                    x.fornavn,
                    x.etternavn,
                    pingvinPoeng[x.id],
                    sisteSemester[x.id],
                    x.fodselsdato,
                    x.telefon))
                .ToList();
        }

        private async Task<HashSet<int>> GetInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            var historie = await GetHistorieForPeople(ids, onlyCurrent);

            foreach (var gruppe in list.ids)
            {
                var filtered = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_gruppe == gruppe)
                    {
                        filtered.Add(record.id_personal);
                    }
                }
                juncts.Add(filtered);
            }

            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.IntersectWith(juncts[i]);
                }
                else
                {
                    result.UnionWith(juncts[i]);
                }
            }

            return new HashSet<int>(result.Intersect(ids));
        }

        private async Task<HashSet<int>> GetEkskluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            var historie = await GetHistorieForPeople(ids, onlyCurrent);

            foreach (var gruppe in list.ids)
            {
                var remove = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_gruppe == gruppe)
                    {
                        remove.Add(record.id_personal);
                    }
                }
                juncts.Add(remove);
            }

            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.UnionWith(juncts[i]);
                }
                else
                {
                    result.IntersectWith(juncts[i]);
                }
            }

            return new HashSet<int>(ids.Except(result));
        }

        private async Task<HashSet<int>> GetInkluderKursIds(FilterList list, HashSet<int> ids)
        {
            var juncts = new List<HashSet<int>>();
            var historie = await _historieKursRepository.GetHistorieForPeople(ids);

            foreach (var kurs in list.ids)
            {
                var filtered = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_kurs == kurs)
                    {
                        filtered.Add(record.id_personal);
                    }
                }
                juncts.Add(filtered);
            }

            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.IntersectWith(juncts[i]);
                }
                else
                {
                    result.UnionWith(juncts[i]);
                }
            }

            return new HashSet<int>(result.Intersect(ids));
        }

        private async Task<HashSet<int>> GetEkskluderKursIds(FilterList list, HashSet<int> ids)
        {
            var juncts = new List<HashSet<int>>();
            var historie = await _historieKursRepository.GetHistorieForPeople(ids);

            foreach (var kurs in list.ids)
            {
                var remove = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_kurs == kurs)
                    {
                        remove.Add(record.id_personal);
                    }
                }
                juncts.Add(remove);
            }

            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.UnionWith(juncts[i]);
                }
                else
                {
                    result.IntersectWith(juncts[i]);
                }
            }

            return new HashSet<int>(ids.Except(result));
        }

        private Task<List<Db.Historie>> GetHistorieForPeople(HashSet<int> ids, bool onlyCurrent)
        {
            var semester = onlyCurrent ? SemesterUtils.GetCurrentSemester(null) : (int?)null;
            return _historieRepository.GetHistorieForPeople(ids, semester);
        }
    }
}
