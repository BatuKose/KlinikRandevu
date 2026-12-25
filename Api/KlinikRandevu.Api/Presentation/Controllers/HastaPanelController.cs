using Entities.Data_Transfer_Objects.HastaPanel;
using Entities.Data_Transfer_Objects.Muayene;
using Entities.Data_Transfer_Objects.MuayeneDegerlendirme;
using Entities.Data_Transfer_Objects.Parametre;
using Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.Wrappers;
using Services.Contracts;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/HastaPanel")]
    [Authorize(Roles = Roller.Hasta)]
    public class HastaPanelController : ControllerBase
    {
        private readonly IServiceManager _ServiceManager;

        public HastaPanelController(IServiceManager serviceManager)
        {
            _ServiceManager = serviceManager;
        }

        [HttpGet("profil")]
        public async Task<IActionResult> ProfilGetir()
        {
            var result = await _ServiceManager.HastaPanelService.ProfilGetirAsync();
            return Ok(ApiResponse<HastaPanelProfilDTO>.SuccessResponse(result));
        }

        [HttpPost("klinik-kaydi")]
        public async Task<IActionResult> KlinikKaydiOlustur([FromBody] HastaPanelKlinikKaydiDTO model)
        {
            var result = await _ServiceManager.HastaPanelService.KlinikKaydiOlusturAsync(model);
            return Ok(ApiResponse<HastaPanelProfilDTO>.SuccessResponse(result, "Hasta kaydınız oluşturuldu"));
        }

        [HttpGet("randevu-secenekleri")]
        public async Task<IActionResult> RandevuSecenekleriGetir()
        {
            var result = await _ServiceManager.HastaPanelService.RandevuSecenekleriGetirAsync();
            return Ok(ApiResponse<List<HastaPanelRandevuSecenekDTO>>.SuccessResponse(result));
        }

        [HttpGet("musait-slotlar")]
        public async Task<IActionResult> MusaitSlotlariGetir([FromQuery] int doktorNo, [FromQuery] int polNo, [FromQuery] DateTime tarih)
        {
            var result = await _ServiceManager.HastaPanelService.MusaitSlotlariGetirAsync(doktorNo, polNo, tarih);
            return Ok(ApiResponse<List<RandevuSlotDTO>>.SuccessResponse(result));
        }

        [HttpGet("randevularim")]
        public async Task<IActionResult> RandevularimGetir()
        {
            var result = await _ServiceManager.HastaPanelService.RandevularimGetirAsync();
            return Ok(ApiResponse<List<HastaPanelRandevuDTO>>.SuccessResponse(result));
        }

        [HttpPost("randevu")]
        public async Task<IActionResult> RandevuAl([FromBody] HastaPanelRandevuAlDTO model)
        {
            await _ServiceManager.HastaPanelService.RandevuAlAsync(model);
            return NoContent();
        }

        [HttpGet("iptal-nedenleri")]
        public async Task<IActionResult> IptalNedenleriGetir()
        {
            var result = await _ServiceManager.HastaPanelService.IptalNedenleriGetirAsync();
            return Ok(ApiResponse<List<RandevuIptalNedeniListeDTO>>.SuccessResponse(result));
        }

        [HttpPatch("randevu/{randevuId:int}/iptal")]
        public async Task<IActionResult> RandevuIptal([FromRoute] int randevuId, [FromBody] HastaPanelRandevuIptalDTO model)
        {
            bool personelMi = User.IsInRole("Personel");
            await _ServiceManager.HastaPanelService.RandevuIptalAsync(randevuId, model,personelMi);
            return NoContent();
        }

        [HttpGet("muayenelerim")]
        public async Task<IActionResult> MuayenelerimGetir()
        {
            var result = await _ServiceManager.HastaPanelService.MuayenelerimGetirAsync();
            return Ok(ApiResponse<List<HastaPanelMuayeneDTO>>.SuccessResponse(result));
        }

        [HttpGet("muayene/{muayeneId:int}")]
        public async Task<IActionResult> MuayeneDetayGetir([FromRoute] int muayeneId)
        {
            var result = await _ServiceManager.HastaPanelService.MuayeneDetayGetirAsync(muayeneId);
            return Ok(ApiResponse<HastaPanelMuayeneDetayDTO>.SuccessResponse(result));
        }

        [HttpPost("muayene/{muayeneId:int}/odeme")]
        public async Task<IActionResult> OdemeYap([FromRoute] int muayeneId)
        {
            var odenen = await _ServiceManager.HastaPanelService.OdemeYapAsync(muayeneId);
            return Ok(ApiResponse<double>.SuccessResponse(odenen, "Ödemeniz alınmıştır"));
        }

        [HttpGet("taahutnamelerim")]
        public async Task<IActionResult> TaahutnamelerimGetir()
        {
            var result = await _ServiceManager.HastaPanelService.TaahutnamelerimGetirAsync();
            return Ok(ApiResponse<List<HastaTaahütnameListeDTO>>.SuccessResponse(result));
        }

        [HttpGet("degerlendirilecek-muayeneler")]
        public async Task<IActionResult> DegerlendirilecekMuayenelerGetir()
        {
            var result = await _ServiceManager.HastaPanelService.DegerlendirilecekMuayenelerGetirAsync();
            return Ok(ApiResponse<List<MuayeneDegerlendirilmesiYapilacaklariGetirDTO>>.SuccessResponse(result));
        }

        [HttpPost("muayene-degerlendirme")]
        public async Task<IActionResult> MuayeneDegerlendir([FromBody] MuayeneDegerlendirmeEkleDTO model)
        {
            await _ServiceManager.HastaPanelService.MuayeneDegerlendirAsync(model);
            return Ok(ApiResponse<object?>.SuccessResponse(null, "Değerlendirmeniz için teşekkür ederiz"));
        }

        [HttpGet("degerlendirmelerim")]
        public async Task<IActionResult> DegerlendirmelerimGetir()
        {
            var result = await _ServiceManager.HastaPanelService.DegerlendirmelerimGetirAsync();
            return Ok(ApiResponse<List<MuayeneDegerlendirmeListeDTO>>.SuccessResponse(result));
        }

        [HttpPut("muayene-degerlendirme/{degerlendirmeId:int}")]
        public async Task<IActionResult> MuayeneDegerlendirmeGuncelle([FromRoute] int degerlendirmeId, [FromBody] MuayeneDegerlendirmeGuncelleDTO model)
        {
            await _ServiceManager.HastaPanelService.MuayeneDegerlendirmeGuncelleAsync(degerlendirmeId, model);
            return Ok(ApiResponse<object?>.SuccessResponse(null, "Değerlendirmeniz güncellendi"));
        }
        [HttpGet("HastaMuayeneDegerlendirmeList")]
        public async Task<IActionResult> HastaMuayeneDegerlendirilmisDoktorlarListAsync()
        {
            var result = await _ServiceManager.MuayeneService.DegerlendirilmisDoktorlarListServisAsync();
            return Ok(ApiResponse<List<DegerlendirilmisDoktorlarList>>.SuccessResponse(result));
        }
        [HttpGet("HastaMuayeneDegerlendirmeDetayList")]
        public async Task<IActionResult> HastaDegerlendirilmisDoktorlarDetayList([FromQuery] int doktorNo)
        {
            var result = await _ServiceManager.MuayeneService.DegerlendirilmisMuayeneKayitlariDetayListAsync(doktorNo, true);
            return Ok(ApiResponse<List<DegerlendirilmisMuayeneKayitlariDetayListDTO>>.SuccessResponse(result));
        }
        [HttpPost("ai/grog/sor")]
        public async Task <IActionResult>HastaGrogSoruSorAsync(string soru)
        {
            var result = await _ServiceManager.AiService.AiYonlendrime(soru);
            return Ok(ApiResponse<string>.SuccessResponse(result));
        }
    }
}
