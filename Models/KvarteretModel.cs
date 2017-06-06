using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public abstract class KvarteretModel 
    {
        [MaxLength(11)] public int id { get; set; }
    }
}