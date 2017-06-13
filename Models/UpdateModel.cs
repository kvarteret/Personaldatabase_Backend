using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Generic
{
    public abstract class UpdateModel<T>
    {
        [Required]
        [MaxLength(11)]
        public int id { get; set; }

        public abstract T UpdateEntityFromModel(T entity);
    }

    public abstract class UpdateModelNoId<T>
    {
        public abstract T UpdateEntityFromModel(T entity);
    }
}