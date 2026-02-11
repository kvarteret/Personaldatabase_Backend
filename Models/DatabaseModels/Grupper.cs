using KvarteretBackend.Models.Generic;
using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Grupper : KvarteretModel
    {
        public string navn { get; set; }
        public string beskrivelse { get; set; }
        public bool aktiv { get; set; }
        public int aktiv_til_og_med { get; set; }
        public int? id_overgruppe { get; set; }

        /// <summary>
        /// 4 levels of discount for the different groups
        /// 3 -> Internal groups in Kvarteret. Ex: Vakt, PR-Etaten, Kraftetaten
        /// 2 -> BORG-medlemmer. Ex: Studentkoret Blandede Akademikere, Arme Riddere, Sirenene
        /// 0 -> External groups with discount. Ex: friByte, BSTV, SRIB
        /// 1 -> Student discount & DORG-medlemmer
        /// null -> No discount
        /// </summary>
        public int? rabatt_trinn { get; set; } = null;

        public Grupper()
        {
            aktiv = true;
            aktiv_til_og_med = 0;
        }
    }

    public class GrupperAddModel : AddModel<Grupper>
    {
        [Required]
        public string navn { get; set; }

        [Required]
        public string beskrivelse { get; set; }

        public override Grupper ToEntity()
        {
            return new Grupper
            {
                navn = navn,
                beskrivelse = beskrivelse
            };
        }
    }

    public class GrupperUpdateModel : UpdateModel<Grupper>
    {
        [Required]
        public string navn { get; set; }

        [Required]
        public string beskrivelse { get; set; }

        public bool aktiv { get; set; }

        public int aktiv_til_og_med { get; set; }

        public int? id_overgruppe { get; set; }
        /// <inheritdoc cref="KvarteretBackend.Models.Database.Grupper.rabatt_trinn"/>
        public int? rabatt_trinn { get; set; }

        public override Grupper UpdateEntityFromModel(Grupper entity)
        {
            entity.navn = navn;
            entity.beskrivelse = beskrivelse;
            entity.aktiv = aktiv;
            entity.aktiv_til_og_med = aktiv_til_og_med;
            entity.id_overgruppe = id_overgruppe;
            entity.opprettet = DateTime.UtcNow;
            entity.rabatt_trinn = rabatt_trinn;
            return entity;
        }
    }

    public class GrupperListItemForAssociatedGroups : KvarteretModel
    {
        public string navn { get; set; }

        public GrupperListItemForAssociatedGroups(int id, string navn)
        {
            this.id = id;
            this.navn = navn;
        }
    }
}
