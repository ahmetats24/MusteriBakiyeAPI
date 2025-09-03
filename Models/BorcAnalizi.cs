using System.ComponentModel.DataAnnotations;

namespace MusteriBakiyeAPI.Models
{
    /// <summary>
    /// Borç analizi için işlem kaydı
    /// Her fatura kesimi ve ödeme işlemi için ayrı kayıt oluşturulur
    /// </summary>
    public class BorcAnalizi
    {
        [Required]
        public DateTime Tarih { get; set; }
        
        [Required]
        public decimal BorcTutari { get; set; }
        
        [Required]
        public string IslemTipi { get; set; } = string.Empty;
        
        [Required]
        public string IslemTuru { get; set; } = string.Empty; // "Fatura" veya "Ödeme"
        
        [Required]
        public decimal ToplamBorc { get; set; }
        
        // Formatlanmış değerler - görselleştirme için
        public string TarihFormatted => Tarih.ToString("dd.MM.yyyy");
        public string BorcTutariFormatted => BorcTutari.ToString("C");
        public string ToplamBorcFormatted => ToplamBorc.ToString("C");
    }

    /// <summary>
    /// Maksimum borç analizi sonucu
    /// Ana amaç: Hangi tarihte en yüksek borca ulaşıldığını tespit etmek
    /// </summary>
    public class MaksimumBorcSonucu
    {
        [Required]
        public int MusteriId { get; set; }
        
        [Required]
        public string MusteriUnvan { get; set; } = string.Empty;
        
        [Required]
        public DateTime MaksBorcTarihi { get; set; }
        
        [Required]
        public decimal MaksBorcTutari { get; set; }
        
        /// <summary>
        /// Borç seyri - görselleştirme için
        /// Her işlemden sonraki toplam borç durumu
        /// </summary>
        public List<BorcAnalizi> BorcSeyri { get; set; } = new List<BorcAnalizi>();
        
        /// <summary>
        /// Maksimum borç tarihinden sonraki işlemler
        /// Borç seyrinin devamını görmek için
        /// </summary>
        public List<BorcAnalizi> MaksBorcSonrasiIslemler { get; set; } = new List<BorcAnalizi>();
        
        // Formatlanmış değerler - kullanıcı arayüzü için
        public string MaksBorcTarihiFormatted => MaksBorcTarihi.ToString("dd.MM.yyyy");
        public string MaksBorcTutariFormatted => MaksBorcTutari.ToString("C");
        public string Aciklama => $"Müşteri {MusteriUnvan} en yüksek borca {MaksBorcTarihiFormatted} tarihinde {MaksBorcTutariFormatted} tutarında ulaşmıştır.";
        
        // İstatistikler
        public int ToplamIslemSayisi => BorcSeyri.Count;
        public int FaturaSayisi => BorcSeyri.Count(x => x.IslemTuru == "Fatura");
        public int OdemeSayisi => BorcSeyri.Count(x => x.IslemTuru == "Ödeme");
        
        // Maksimum borç sonrası istatistikler
        public int MaksBorcSonrasiIslemSayisi => MaksBorcSonrasiIslemler.Count;
        public decimal GuncelBorc => BorcSeyri.Any() ? BorcSeyri.Last().ToplamBorc : 0;
        public string GuncelBorcFormatted => GuncelBorc.ToString("C");
        
        // Borç değişim analizi
        public decimal BorcDegisimi => GuncelBorc - MaksBorcTutari;
        public string BorcDegisimiFormatted => BorcDegisimi.ToString("C");
        public string BorcDegisimiDurumu => BorcDegisimi < 0 ? "Azaldı" : BorcDegisimi > 0 ? "Arttı" : "Değişmedi";
    }

    /// <summary>
    /// Müşteri özet bilgileri
    /// Genel durum değerlendirmesi için
    /// </summary>
    public class MusteriOzet
    {
        [Required]
        public Musteri Musteri { get; set; } = new Musteri();
        
        [Required]
        public int ToplamFaturaSayisi { get; set; }
        
        [Required]
        public decimal ToplamFaturaTutari { get; set; }
        
        [Required]
        public int OdenecekFaturaSayisi { get; set; }
        
        [Required]
        public decimal OdenecekTutar { get; set; }
        
        [Required]
        public DateTime MaksimumBorcTarihi { get; set; }
        
        [Required]
        public decimal MaksimumBorcTutari { get; set; }
        
        public DateTime? SonFaturaTarihi { get; set; }
        public DateTime? SonOdemeTarihi { get; set; }
        
        // Formatlanmış değerler - kullanıcı arayüzü için
        public string ToplamFaturaTutariFormatted => ToplamFaturaTutari.ToString("C");
        public string OdenecekTutarFormatted => OdenecekTutar.ToString("C");
        public string MaksimumBorcTutariFormatted => MaksimumBorcTutari.ToString("C");
        public string MaksimumBorcTarihiFormatted => MaksimumBorcTarihi.ToString("dd.MM.yyyy");
        public string SonFaturaTarihiFormatted => SonFaturaTarihi?.ToString("dd.MM.yyyy") ?? "Yok";
        public string SonOdemeTarihiFormatted => SonOdemeTarihi?.ToString("dd.MM.yyyy") ?? "Yok";
    }
}