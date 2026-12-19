using Entities.Data_Transfer_Objects.Ai.Grog;
using Entities.Exeptions.CustomExceptions;
using Entities.Models;
using Repositories.Contracts;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace Services
{
    public class AiManager: AiService
    {
        private readonly IRepositoryManager _repositoryManager;
        private readonly IHttpClientFactory _httpClient;

        private const string Talimat = """
        Sen bir kliniğin hasta asistanısın. Türkçe, sade ve en fazla 4 cümle yaz.
        Teşhis koyma, ilaç adı veya doz verme.
        Genel rahatlatıcı öneriler ver ve hangi bölüme gidebileceğini söyle.
        Acil belirti varsa önce 112'yi aramasını söyle.
        Sağlık dışı sorulara cevap verme.
        """;

        public AiManager(IRepositoryManager repositoryManager, IHttpClientFactory httpClient)
        {
            _repositoryManager=repositoryManager;
            _httpClient=httpClient;
        }
        private void parametreEke(string paramName)
        {
            var paramEkle = new SistemParametresi()
            {
                ParametreAdi=paramName,
                Deger1="HAYIR",
                Deger2=null,
                Deger3=null,
                Deger4=null,
                Deger5= null,
                Aktif=true
            };
            _repositoryManager.SistemParametresi.Ekle(paramEkle);
            _repositoryManager.Save();
        }
        public async Task<string> AiYonlendrime(string mesaj)
        {
            var param = await _repositoryManager.SistemParametresi.GetirAsync("AI_ACIK_MI");
            if (param is null)
            {
                parametreEke("AI_ACIK_MI");
                throw new BadRequestException("Kurumunuz yapay zeka özelliği açık değildir");
            }

            if (param.Deger1?.Trim().ToUpperInvariant() != "EVET")
                throw new BadRequestException("Kurumunuz yapay zeka özelliği açık değildir");

            var saglayici = param.Deger2?.Trim().ToUpperInvariant();
            return saglayici switch
            {
                "GROG" => await GrogSoruSor(mesaj),
                _ => throw new BadRequestException("Yapay zeka sağlayıcısı tanımlı değil, AI_ACIK_MI parametresinin Deger2 alanını kontrol ediniz")
            };
        }
        private async Task<string>GrogSoruSor(string soru)
        {
            if (string.IsNullOrWhiteSpace(soru) || soru.Length > 500)
                throw new BadRequestException("Soru 1-500 karakter olmalı.");

            var key = await _repositoryManager.AiRepository.GroqKeyGetirAsync();
            if(string.IsNullOrEmpty(key) )
            {
                throw new NotFoundException("Grog Ai token bilgisini bulunamadı kontrol ediniz");
            }
            var body = new GroqIstekDto
            {
                Mesajlar=new List<GroqMesajDto>
                {
                    new() {Rol="system",Icerik=Talimat},
                    new() {Rol="user",Icerik=soru}
                }
            };

            using var istek = new HttpRequestMessage(HttpMethod.Post, "chat/completions");

            istek.Headers.Authorization=new AuthenticationHeaderValue("Bearer", key.Trim());
            istek.Content = JsonContent.Create(body);

            var http = _httpClient.CreateClient("Groq");
            using var cevap= await http.SendAsync(istek);

            if(!cevap.IsSuccessStatusCode)
            {
                throw new BadRequestException($"AI cevap vermedi: {(int)cevap.StatusCode}");
            }

            var sonuc = await cevap.Content.ReadFromJsonAsync<GroqCevapDto>();
            var metin = sonuc?.Secenekler.FirstOrDefault() ?.Mesaj.Icerik;

            if (string.IsNullOrWhiteSpace(metin))
                throw new BadRequestException("AI boş cevap döndü.");

            return metin.Trim();
        }
    }
}
