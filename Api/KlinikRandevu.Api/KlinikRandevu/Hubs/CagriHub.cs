using Entities.Data_Transfer_Objects.HastaCagri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Services;
using Services.Contracts;

namespace KlinikRandevu.Hubs
{
    [AllowAnonymous]
    public class CagriHub : Hub
    {
        public const string Yol = "/hubs/cagri";
        public const string HastaCagrildiMesaji = "HastaCagrildi";
        public const string CagriGuncellendiMesaji = "CagriGuncellendi";
        private const string TumPolikliniklerGrubu = "ekran-tum";

        private readonly IServiceManager _serviceManager;

        public CagriHub(IServiceManager serviceManager)
        {
            _serviceManager = serviceManager;
        }

        public static string PoliklinikGrubu(int polNo) => $"ekran-pol-{polNo}";

        public static IReadOnlyList<string> HedefGruplar(HastaCagriEkranDTO cagri)
        {
            return new[] { TumPolikliniklerGrubu, PoliklinikGrubu(cagri.PolNo) };
        }

        public override async Task OnConnectedAsync()
        {
            var istek = Context.GetHttpContext()?.Request;
            var anahtar = istek?.Query["anahtar"].ToString();
            if (!await _serviceManager.HastaCagriService.EkranAnahtariGecerliMi(anahtar))
            {
                Context.Abort();
                return;
            }

            var polNolar = HastaCagriManager.PoliklinikListesiCoz(istek?.Query["pol"].ToString());
            var gruplar = polNolar.Count > 0
                ? polNolar.Select(PoliklinikGrubu)
                : new[] { TumPolikliniklerGrubu };
            foreach (var grup in gruplar)
                await Groups.AddToGroupAsync(Context.ConnectionId, grup);
            await base.OnConnectedAsync();
        }
    }
}
