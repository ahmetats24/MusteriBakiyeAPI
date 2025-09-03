using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using MusteriBakiyeAPI.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace MusteriBakiyeAPI.Repositories
{
    /// <summary>
    /// Müşteri borç analizi repository'si
    /// Ana amaç: Seçilen müşterinin belirli dönemde maksimum borç bakiyesine ulaştığı tarihi tespit etmek
    /// </summary>
    public class MusteriRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<MusteriRepository> _logger;

        public MusteriRepository(IConfiguration configuration, ILogger<MusteriRepository> logger)
        {
            _connectionString = configuration.GetConnectionString("OracleDb") 
                ?? throw new InvalidOperationException("OracleDb connection string not found");
            _logger = logger;
        }

        /// <summary>
        /// Oracle veritabanı bağlantısını test eder
        /// </summary>
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var connection = new OracleConnection(_connectionString);
                await connection.OpenAsync();
                _logger.LogInformation("Oracle veritabanı bağlantısı başarılı");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Oracle bağlantı hatası: {Message}", ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Tüm müşterileri listeler
        /// </summary>
        public async Task<List<Musteri>> GetMusterilerAsync()
        {
            try
            {
                using var connection = new OracleConnection(_connectionString);
                const string sql = @"
                    SELECT ID, TRIM(UNVAN) AS UNVAN 
                    FROM MUSTERI_TANIM_TABLE 
                    ORDER BY UNVAN";
                
                var result = await connection.QueryAsync<dynamic>(sql);
                var musteriler = new List<Musteri>();
                
                foreach (var row in result)
                {
                    musteriler.Add(new Musteri
                    {
                        Id = Convert.ToInt32(row.ID),
                        Unvan = row.UNVAN?.ToString() ?? string.Empty
                    });
                }
                
                _logger.LogInformation("Müşteri listesi başarıyla çekildi. Toplam: {Count}", musteriler.Count);
                return musteriler;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Müşteri listesi çekilirken hata: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Belirli bir müşteriyi ID'ye göre getirir
        /// </summary>
        public async Task<Musteri?> GetMusteriByIdAsync(int musteriId)
        {
            try
            {
                using var connection = new OracleConnection(_connectionString);
                const string sql = @"
                    SELECT ID, TRIM(UNVAN) AS UNVAN 
                    FROM MUSTERI_TANIM_TABLE 
                    WHERE ID = :MUSTERI_ID";
                
                var result = await connection.QueryFirstOrDefaultAsync<dynamic>(sql, new { MUSTERI_ID = musteriId });
                
                if (result == null)
                {
                    _logger.LogWarning("Müşteri bulunamadı: {MusteriId}", musteriId);
                    return null;
                }
                
                var musteri = new Musteri
                {
                    Id = Convert.ToInt32(result.ID),
                    Unvan = result.UNVAN?.ToString() ?? string.Empty
                };
                
                _logger.LogInformation("Müşteri bulundu: {MusteriId} - {Unvan}", musteri.Id, musteri.Unvan);
                return musteri;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Müşteri bilgisi çekilirken hata: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Müşterinin tüm faturalarını getirir (ödemiş ve ödememiş)
        /// Fatura kesim tarihleri ve ödeme tarihleri dikkate alınır
        /// </summary>
        public async Task<List<Fatura>> GetMusteriFaturalariAsync(int musteriId)
        {
            try
            {
                using var connection = new OracleConnection(_connectionString);
                const string sql = @"
                    SELECT ID, MUSTERI_ID, 
                           TO_CHAR(FATURA_TARIHI, 'YYYY-MM-DD') AS FATURA_TARIHI_STRING, 
                           FATURA_TUTARI, 
                           CASE WHEN ODEME_TARIHI IS NOT NULL 
                                THEN TO_CHAR(ODEME_TARIHI, 'YYYY-MM-DD') 
                                ELSE NULL END AS ODEME_TARIHI_STRING
                    FROM MUSTERI_FATURA_TABLE 
                    WHERE MUSTERI_ID = :MUSTERI_ID
                    ORDER BY FATURA_TARIHI, ID";
                
                var result = await connection.QueryAsync<dynamic>(sql, new { MUSTERI_ID = musteriId });
                
                var faturalar = new List<Fatura>();
                foreach (var row in result)
                {
                    var fatura = new Fatura
                    {
                        Id = Convert.ToInt32(row.ID),
                        MusteriId = Convert.ToInt32(row.MUSTERI_ID),
                        FaturaTutari = Convert.ToDecimal(row.FATURA_TUTARI),
                        FaturaTarihiString = row.FATURA_TARIHI_STRING?.ToString() ?? string.Empty,
                        OdemeTarihiString = row.ODEME_TARIHI_STRING?.ToString()
                    };
                    faturalar.Add(fatura);
                }
                
                _logger.LogInformation("Müşteri {MusteriId} için {Count} fatura çekildi", musteriId, faturalar.Count);
                return faturalar;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fatura listesi çekilirken hata: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Müşterinin maksimum borç bakiyesine ulaştığı tarihi ve borç seyrini analiz eder
        /// Bu metod projenin ana amacını gerçekleştirir
        /// </summary>
        public async Task<MaksimumBorcSonucu> GetMaksimumBorcAnaliziAsync(int musteriId)
        {
            try
            {
                var musteri = await GetMusteriByIdAsync(musteriId);
                if (musteri == null)
                    throw new ArgumentException($"Müşteri bulunamadı: {musteriId}");

                var faturalar = await GetMusteriFaturalariAsync(musteriId);
                if (!faturalar.Any())
                {
                    _logger.LogWarning("Müşteri {MusteriId} için fatura bulunamadı", musteriId);
                    return new MaksimumBorcSonucu
                    {
                        MusteriId = musteriId,
                        MusteriUnvan = musteri.Unvan,
                        MaksBorcTarihi = DateTime.MinValue,
                        MaksBorcTutari = 0,
                        BorcSeyri = new List<BorcAnalizi>()
                    };
                }

                // Borç seyrini hesapla (fatura kesim ve ödeme tarihleri dikkate alınarak)
                var borcSeyri = HesaplaBorcSeyri(faturalar);
                
                // Maksimum borç bakiyesine ulaşılan tarihi bul
                var maksBorc = borcSeyri.OrderByDescending(x => x.ToplamBorc).FirstOrDefault();
                
                // Maksimum borç sonrası işlemleri analiz et
                var maksBorcSonrasiIslemler = borcSeyri
                    .Where(x => x.Tarih > maksBorc?.Tarih)
                    .OrderBy(x => x.Tarih)
                    .ToList();
                
                var sonuc = new MaksimumBorcSonucu
                {
                    MusteriId = musteriId,
                    MusteriUnvan = musteri.Unvan,
                    MaksBorcTarihi = maksBorc?.Tarih ?? DateTime.MinValue,
                    MaksBorcTutari = maksBorc?.ToplamBorc ?? 0,
                    BorcSeyri = borcSeyri,
                    MaksBorcSonrasiIslemler = maksBorcSonrasiIslemler
                };
                
                _logger.LogInformation("Müşteri {MusteriId} maksimum borç analizi tamamlandı. Maks borç: {MaksBorc} - Tarih: {Tarih}", 
                    musteriId, sonuc.MaksBorcTutariFormatted, sonuc.MaksBorcTarihiFormatted);
                
                return sonuc;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Maksimum borç analizi yapılırken hata: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Müşteri özet bilgilerini getirir
        /// </summary>
        public async Task<MusteriOzet> GetMusteriOzetAsync(int musteriId)
        {
            try
            {
                var musteri = await GetMusteriByIdAsync(musteriId);
                if (musteri == null)
                    throw new ArgumentException($"Müşteri bulunamadı: {musteriId}");

                var faturalar = await GetMusteriFaturalariAsync(musteriId);
                var analiz = await GetMaksimumBorcAnaliziAsync(musteriId);

                var ozet = new MusteriOzet
                {
                    Musteri = musteri,
                    ToplamFaturaSayisi = faturalar.Count,
                    ToplamFaturaTutari = faturalar.Sum(f => f.FaturaTutari),
                    OdenecekFaturaSayisi = faturalar.Count(f => !f.OdemeTarihi.HasValue),
                    OdenecekTutar = faturalar.Where(f => !f.OdemeTarihi.HasValue).Sum(f => f.FaturaTutari),
                    MaksimumBorcTarihi = analiz.MaksBorcTarihi,
                    MaksimumBorcTutari = analiz.MaksBorcTutari,
                    SonFaturaTarihi = faturalar.Any() ? faturalar.Max(f => f.FaturaTarihi) : null,
                    SonOdemeTarihi = faturalar.Where(f => f.OdemeTarihi.HasValue).Any() ? 
                        faturalar.Where(f => f.OdemeTarihi.HasValue).Max(f => f.OdemeTarihi) : null
                };
                
                _logger.LogInformation("Müşteri {MusteriId} özet bilgileri hazırlandı", musteriId);
                return ozet;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Müşteri özet bilgileri hazırlanırken hata: {Message}", ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Borç seyrini hesaplar
        /// Fatura kesim tarihleri ve ödeme tarihleri dikkate alınarak running balance hesaplanır
        /// Ödeme sırası fatura kesim tarihinden bağımsız olabilir
        /// </summary>
        private List<BorcAnalizi> HesaplaBorcSeyri(List<Fatura> faturalar)
        {
            var islemler = new List<BorcAnalizi>();
            
            // 1. Fatura kesim tarihlerini ekle (borç artırır)
            foreach (var fatura in faturalar)
            {
                islemler.Add(new BorcAnalizi
                {
                    Tarih = fatura.FaturaTarihi,
                    BorcTutari = fatura.FaturaTutari,
                    IslemTipi = $"Fatura #{fatura.Id} - {fatura.FaturaTutari:C}",
                    IslemTuru = "Fatura"
                });
            }
            
            
            // 2. Ödeme tarihlerini ekle (eğer ödeme yapılmışsa - borç azaltır)
            foreach (var fatura in faturalar.Where(f => f.OdemeTarihi.HasValue))
            {
                islemler.Add(new BorcAnalizi
                {
                    Tarih = fatura.OdemeTarihi!.Value,
                    BorcTutari = -fatura.FaturaTutari,
                    IslemTipi = $"Ödeme #{fatura.Id} - {fatura.FaturaTutari:C}",
                    IslemTuru = "Ödeme"
                });
            }
            
            // 3. Tarihe göre sırala, aynı tarihte ödemeleri önce işle
            // Bu sayede ödeme sırası fatura kesim tarihinden bağımsız olur
            islemler = islemler.OrderBy(x => x.Tarih)
                              .ThenBy(x => x.IslemTuru == "Ödeme" ? 0 : 1) // Aynı tarihte ödemeleri önce işle
                              .ToList();
            
            // 4. Running balance hesapla (her işlemden sonra toplam borç)
            decimal toplamBorc = 0;
            foreach (var islem in islemler)
            {
                toplamBorc += islem.BorcTutari;
                islem.ToplamBorc = toplamBorc;
            }
            
            _logger.LogInformation("Borç seyri hesaplandı. Toplam işlem: {Count}", islemler.Count);
            return islemler;
        }
    }
}