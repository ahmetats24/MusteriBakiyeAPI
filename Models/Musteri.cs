using System.ComponentModel.DataAnnotations;

namespace MusteriBakiyeAPI.Models
{
    /// <summary>
    /// Müşteri tanım bilgileri
    /// Borç analizi yapılacak müşteri
    /// </summary>
    public class Musteri
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        [StringLength(255)]
        public string Unvan { get; set; } = string.Empty;
        
        /// <summary>
        /// Müşteri unvanının temizlenmiş hali
        /// </summary>
        public string UnvanTemiz => Unvan?.Trim() ?? string.Empty;
    }
}