using KvarteretBackend.Models.Generic;
using KvarteretBackend.Utils;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Historie_Kurs : KvarteretModel
    {
        public int id_personal { get; set; }
        public int id_kurs { get; set; }
        public int gjennomfort_dato { get; set; }

        public Historie_Kurs() : base() { }
    }

    public class HistorieKursAddModel : AddModel<Historie_Kurs>
    {
        [Required]
        public int id_personal { get; set; }

        [Required]
        public int id_kurs { get; set; }

        [Required]
        public int gjennomfort_dato { get; set; }

        public override Historie_Kurs ToEntity()
        {
            return new Historie_Kurs
            {
                id_personal = id_personal,
                id_kurs = id_kurs,
                gjennomfort_dato = gjennomfort_dato
            };
        }
    }

    public class HistorieKursUpdateModel : UpdateModel<Historie_Kurs>
    {
        [Required]
        public int gjennomfort_dato { get; set; }

        public override Historie_Kurs UpdateEntityFromModel(Historie_Kurs entity)
        {
            entity.gjennomfort_dato = gjennomfort_dato;
            return entity;
        }
    }

    public class HistorieKursListItemForKurs : KvarteretModel
    {
        public int id_personal { get; set; }
        public string personnavn { get; set; }
        public int semester { get; set; }
        public string semesterString { get; set; }

        public HistorieKursListItemForKurs(int id, int id_personal, string personnavn, int semester)
        {
            this.id = id;
            this.id_personal = id_personal;
            this.personnavn = personnavn;
            this.semester = semester;
            this.semesterString = SemesterUtils.GetSemesterString(semester);
        }
    }

    public class HistorieKursListItemForPersonal : KvarteretModel
    {
        public int kursId { get; set; }
        public string kursnavn { get; set; }
        public string semester { get; set; }

        public HistorieKursListItemForPersonal(int id, int kursId, string kursnavn, int semester)
        {
            this.id = id;
            this.kursId = kursId;
            this.kursnavn = kursnavn;
            this.semester = SemesterUtils.GetSemesterString(semester);
        }
    }

}
