using Entities.Data_Transfer_Objects.HastaCagri;
using Microsoft.AspNetCore.SignalR;
using Services.Contracts;

namespace KlinikRandevu.Hubs
{
    public class CagriYayinci : ICagriYayinci
    {
        private readonly IHubContext<CagriHub> _hubContext;
        private readonly ILogger<CagriYayinci> _logger;

        public CagriYayinci(IHubContext<CagriHub> hubContext, ILogger<CagriYayinci> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public Task CagriYayinla(HastaCagriEkranDTO cagri) => Gonder(CagriHub.HastaCagrildiMesaji, cagri);

        public Task CagriGuncelle(HastaCagriEkranDTO cagri) => Gonder(CagriHub.CagriGuncellendiMesaji, cagri);

        private async Task Gonder(string mesaj, HastaCagriEkranDTO cagri)
        {
            try
            {
                await _hubContext.Clients.Groups(CagriHub.HedefGruplar(cagri)).SendAsync(mesaj, cagri);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hasta çağrısı ekrana gönderilemedi. CagriId: {CagriId}", cagri.Id);
            }
        }
    }
}
