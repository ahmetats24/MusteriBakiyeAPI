using Microsoft.AspNetCore.Mvc;
using MusteriBakiyeAPI.Models;
using MusteriBakiyeAPI.Repositories;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Logging;

namespace MusteriBakiyeAPI.Controllers
{
    /// <summary>
    /// Müşteri Borç Analizi Controller'ı
    /// Ana amaç: Seçilen müşterinin maksimum borç bakiyesine ulaştığı tarihi tespit etmek
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class MusteriController : ControllerBase
    {
        private readonly MusteriRepository _repository;
        private readonly ILogger<MusteriController> _logger;

        public MusteriController(MusteriRepository repository, ILogger<MusteriController> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        /// <summary>
        /// Oracle veritabanı bağlantısını test eder
        /// </summary>
        [HttpGet("test-connection")]
        public async Task<ActionResult> TestConnection()
        {
            try
            {
                var isConnected = await _repository.TestConnectionAsync();
                if (isConnected)
                {
                    return Ok(new { 
                        message = "Oracle veritabanı bağlantısı başarılı", 
                        status = "OK",
                        timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }
                else
                {
                    return StatusCode(500, new { 
                        message = "Oracle veritabanı bağlantısı başarısız", 
                        status = "ERROR",
                        timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Bağlantı testi hatası");
                return StatusCode(500, new { 
                    message = "Bağlantı testi hatası", 
                    error = ex.Message,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Tüm müşterileri listeler
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<Musteri>>> GetMusteriler()
        {
            try
            {
                var musteriler = await _repository.GetMusterilerAsync();
                return Ok(new
                {
                    data = musteriler,
                    count = musteriler.Count,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Müşteri listesi");
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından müşteri listesi çekilemedi",
                    details = ex.Message,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Müşteri listesi hatası");
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Müşterinin maksimum borç bakiyesine ulaştığı tarihi tespit eder
        /// Bu endpoint projenin ana amacını gerçekleştirir
        /// </summary>
        [HttpGet("{id}/maks-borc")]
        public async Task<ActionResult<MaksimumBorcSonucu>> GetMaksBorc(int id)
        {
            try
            {
                var result = await _repository.GetMaksimumBorcAnaliziAsync(id);
                return Ok(new
                {
                    data = result,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Müşteri bulunamadı: {MusteriId}", id);
                return NotFound(new { 
                    error = "Müşteri bulunamadı", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Maksimum borç analizi: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından maksimum borç analizi yapılamadı",
                    details = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Maksimum borç analizi hatası: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Müşterinin fatura listesini getirir
        /// Fatura kesim tarihleri ve ödeme tarihleri dahil
        /// </summary>
        [HttpGet("{id}/faturalar")]
        public async Task<ActionResult<List<Fatura>>> GetMusteriFaturalari(int id)
        {
            try
            {
                var faturalar = await _repository.GetMusteriFaturalariAsync(id);
                return Ok(new
                {
                    data = faturalar,
                    count = faturalar.Count,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Fatura listesi: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından fatura listesi çekilemedi",
                    details = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fatura listesi hatası: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Müşterinin borç seyrini getirir (tüm işlemler)
        /// Borç seyrinin görselleştirilmesi için kullanılır
        /// </summary>
        [HttpGet("{id}/borc-seyri")]
        public async Task<ActionResult<List<BorcAnalizi>>> GetBorcSeyri(int id)
        {
            try
            {
                var analiz = await _repository.GetMaksimumBorcAnaliziAsync(id);
                return Ok(new
                {
                    data = analiz.BorcSeyri,
                    count = analiz.BorcSeyri.Count,
                    musteriId = id,
                    musteriUnvan = analiz.MusteriUnvan,
                    maksimumBorcTarihi = analiz.MaksBorcTarihiFormatted,
                    maksimumBorcTutari = analiz.MaksBorcTutariFormatted,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Müşteri bulunamadı: {MusteriId}", id);
                return NotFound(new { 
                    error = "Müşteri bulunamadı", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Borç seyri: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından borç seyri çekilemedi",
                    details = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Borç seyri hatası: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Müşterinin özet bilgilerini getirir
        /// </summary>
        [HttpGet("{id}/ozet")]
        public async Task<ActionResult<MusteriOzet>> GetMusteriOzet(int id)
        {
            try
            {
                var ozet = await _repository.GetMusteriOzetAsync(id);
                return Ok(new
                {
                    data = ozet,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Müşteri bulunamadı: {MusteriId}", id);
                return NotFound(new { 
                    error = "Müşteri bulunamadı", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Müşteri özet: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından müşteri özet bilgileri çekilemedi",
                    details = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Müşteri özet hatası: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Maksimum borç bilgisini basit formatta getirir
        /// Ana amaç: Hangi tarihte en yüksek borca ulaşıldığını göstermek
        /// </summary>
        [HttpGet("{id}/maks-borc-basit")]
        public async Task<ActionResult> GetMaksBorcBasit(int id)
        {
            try
            {
                var analiz = await _repository.GetMaksimumBorcAnaliziAsync(id);
                
                var sonuc = new
                {
                    musteriId = analiz.MusteriId,
                    musteriUnvan = analiz.MusteriUnvan,
                    maksimumBorcTarihi = analiz.MaksBorcTarihiFormatted,
                    maksimumBorcTutari = analiz.MaksBorcTutariFormatted,
                    aciklama = analiz.Aciklama,
                    toplamIslemSayisi = analiz.ToplamIslemSayisi,
                    faturaSayisi = analiz.FaturaSayisi,
                    odemeSayisi = analiz.OdemeSayisi,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return Ok(sonuc);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Müşteri bulunamadı: {MusteriId}", id);
                return NotFound(new { 
                    error = "Müşteri bulunamadı", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Maksimum borç basit: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından maksimum borç bilgisi çekilemedi",
                    details = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Maksimum borç basit hatası: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Detaylı maksimum borç analizi getirir
        /// Borç seyrinin görselleştirilmesi için tüm detayları içerir
        /// </summary>
        [HttpGet("{id}/maks-borc-detayli")]
        public async Task<ActionResult> GetMaksBorcDetayli(int id)
        {
            try
            {
                var analiz = await _repository.GetMaksimumBorcAnaliziAsync(id);
                
                var sonuc = new
                {
                    musteriId = analiz.MusteriId,
                    musteriUnvan = analiz.MusteriUnvan,
                    maksimumBorcTarihi = analiz.MaksBorcTarihiFormatted,
                    maksimumBorcTutari = analiz.MaksBorcTutariFormatted,
                    guncelBorc = analiz.GuncelBorcFormatted,
                    borcDegisimi = analiz.BorcDegisimiFormatted,
                    borcDegisimiDurumu = analiz.BorcDegisimiDurumu,
                    aciklama = analiz.Aciklama,
                    toplamIslemSayisi = analiz.ToplamIslemSayisi,
                    faturaSayisi = analiz.FaturaSayisi,
                    odemeSayisi = analiz.OdemeSayisi,
                    maksBorcSonrasiIslemSayisi = analiz.MaksBorcSonrasiIslemSayisi,
                    borcSeyri = analiz.BorcSeyri.Select(x => new
                    {
                        tarih = x.TarihFormatted,
                        islemTipi = x.IslemTipi,
                        islemTuru = x.IslemTuru,
                        borcTutari = x.BorcTutariFormatted,
                        toplamBorc = x.ToplamBorcFormatted
                    }),
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return Ok(sonuc);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Müşteri bulunamadı: {MusteriId}", id);
                return NotFound(new { 
                    error = "Müşteri bulunamadı", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle hatası - Maksimum borç detaylı: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Veritabanı hatası", 
                    message = "Oracle veritabanından maksimum borç analizi yapılamadı",
                    details = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Maksimum borç detaylı hatası: {MusteriId}", id);
                return StatusCode(500, new { 
                    error = "Sunucu hatası", 
                    message = ex.Message,
                    musteriId = id,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }
    }
}