using Entities.Data_Transfer_Objects.HastaCagri;
using Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.Wrappers;
using Services.Contracts;

namespace Presentation.Controllers
{
    [ApiController]
    [Authorize(Roles = Roller.Personel)]
    [Route("api/HastaCagri")]
    public class HastaCagriController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;

        public HastaCagriController(IServiceManager serviceManager)
        {
            _serviceManager = serviceManager;
        }

        [HttpPost("cagir/{muayeneId}")]
        public async Task<IActionResult> HastaCagir([FromRoute] int muayeneId)
        {
            var result = await _serviceManager.HastaCagriService.HastaCagir(muayeneId);
            return Ok(ApiResponse<HastaCagriEkranDTO>.SuccessResponse(result, "Hasta çağrıldı"));
        }

        [HttpPost("gelmedi/{muayeneId}")]
        public async Task<IActionResult> GelmediIsaretle([FromRoute] int muayeneId)
        {
            var result = await _serviceManager.HastaCagriService.GelmediIsaretle(muayeneId);
            return Ok(ApiResponse<HastaCagriEkranDTO>.SuccessResponse(result, "Hasta gelmedi olarak işaretlendi"));
        }

        [HttpGet("durumlar")]
        public async Task<IActionResult> DurumlariGetir([FromQuery] int polNo, [FromQuery] DateTime tarih)
        {
            var result = await _serviceManager.HastaCagriService.DurumlariGetir(polNo, tarih);
            return Ok(ApiResponse<List<HastaCagriDurumDTO>>.SuccessResponse(result));
        }

        [HttpGet("ekran-ayarlari")]
        public async Task<IActionResult> EkranAyarlariGetir()
        {
            var result = await _serviceManager.HastaCagriService.EkranAyarlariGetir();
            return Ok(ApiResponse<HastaCagriEkranAyarDTO>.SuccessResponse(result));
        }

        [HttpGet("rapor")]
        public async Task<IActionResult> RaporGetir([FromQuery] DateTime baslangic, [FromQuery] DateTime bitis)
        {
            var result = await _serviceManager.HastaCagriService.RaporGetir(baslangic, bitis);
            return Ok(ApiResponse<List<HastaCagriRaporDTO>>.SuccessResponse(result));
        }

        [AllowAnonymous]
        [HttpGet("ekran/son-cagrilar")]
        public async Task<IActionResult> EkranVerisiGetir([FromQuery] string? anahtar, [FromQuery] string? pol)
        {
            var result = await _serviceManager.HastaCagriService.EkranVerisiGetir(anahtar, pol);
            return Ok(ApiResponse<HastaCagriEkranVeriDTO>.SuccessResponse(result));
        }
    }
}
