using KvarteretBackend.Models.Generic;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace KvarteretBackend.Models.Database
{
    public class Historie : KvarteretModel
    {
        public int id_personal { get; set; }
        public int id_gruppe { get; set; }
        [ForeignKey("id_gruppe")]
        public virtual Grupper gruppe { get; set; }
        public int? id_verv { get; set; }
        [ForeignKey("id_verv")]
        public virtual Verv verv { get; set; }
        public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public Historie() : base() { }
    }

    public class HistorieAddModel : AddModel<Historie>
    {
        [Required]
        public int id_personal { get; set; }

        [Required]
        public int id_gruppe { get; set; }

        public int? id_verv { get; set; }

        [Required]
        public int semester { get; set; }

        [Required]
        public bool signert_kontrakt { get; set; }

        public override Historie ToEntity()
        {
            return new Historie
            {
                id_personal = id_personal,
                id_gruppe = id_gruppe,
                id_verv = id_verv,
                semester = semester,
                signert_kontrakt = signert_kontrakt
            };
        }
    }

    public class HistorieUpdateModel : UpdateModel<Historie>
    {
        public int? id_verv { get; set; }

        [Required]
        public bool signert_kontrakt { get; set; }

        public override Historie UpdateEntityFromModel(Historie entity)
        {
            entity.id_verv = id_verv;
            entity.signert_kontrakt = signert_kontrakt;
            return entity;
        }
    }

    public class HistorieListItemForPersonal : KvarteretModel
    {
        public int id_gruppe { get; set; }
        public string gruppenavn { get; set; }
        public int? id_verv { get; set; }
        public string verv { get; set; }
        public int pingvinPoeng { get; set; }
        public string semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public HistorieListItemForPersonal(int id, int id_gruppe, string gruppenavn, int? id_verv, string verv, int pingvinPoeng, string semester, bool signert_kontrakt)
        {
            this.id = id;
            this.id_gruppe = id_gruppe;
            this.gruppenavn = gruppenavn;
            this.id_verv = id_verv;
            this.verv = verv;
            this.pingvinPoeng = pingvinPoeng;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }

    public class HistorieListItemForGruppe : KvarteretModel
    {
        public int id_personal { get; set; }
        public string personnavn { get; set; }
        public int? id_verv { get; set; }
        public string verv { get; set; }
        public string telefon { get; set; }
        public List<Personal_Kort> internkort { get; set; }
        public string semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public HistorieListItemForGruppe(int id, int id_personal, string personnavn,
            int? id_verv, string verv, string telefon, List<Personal_Kort> internkort,
            string semester, bool signert_kontrakt)
        {
            this.id = id;
            this.id_personal = id_personal;
            this.personnavn = personnavn;
            this.id_verv = id_verv;
            this.verv = verv;
            this.telefon = telefon;
            this.internkort = internkort;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }
}
