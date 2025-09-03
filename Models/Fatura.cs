using System.ComponentModel.DataAnnotations;

namespace MusteriBakiyeAPI.Models
{
    /// <summary>
    /// Müşteri fatura bilgileri
    /// Fatura kesim tarihi ve ödeme tarihi dikkate alınarak borç hesaplaması yapılır
    /// </summary>
    public class Fatura
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int MusteriId { get; set; }
        
        [Required]
        public DateTime FaturaTarihi { get; set; }
        
        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Fatura tutarı negatif olamaz")]
        public decimal FaturaTutari { get; set; }
        
        /// <summary>
        /// Faturanın ödendiği tarih
        /// NULL ise henüz ödenmemiştir
        /// </summary>
        public DateTime? OdemeTarihi { get; set; }
        
        // Oracle'dan gelen string tarihleri DateTime'a çevirmek için
        public string FaturaTarihiString 
        { 
            get => FaturaTarihi.ToString("yyyy-MM-dd");
            set => FaturaTarihi = DateTime.Parse(value);
        }
        
        public string? OdemeTarihiString 
        { 
            get => OdemeTarihi?.ToString("yyyy-MM-dd");
            set => OdemeTarihi = string.IsNullOrEmpty(value) ? null : DateTime.Parse(value);
        }
        
        /// <summary>
        /// Fatura ödenmiş mi?
        /// </summary>
        public bool Odendi => OdemeTarihi.HasValue;
        
        /// <summary>
        /// Fatura ödenmemiş mi?
        /// </summary>
        public bool Odenecek => !OdemeTarihi.HasValue;
    }
}