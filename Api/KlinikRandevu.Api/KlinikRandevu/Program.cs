using Hangfire;
using KlinikRandevu.Extensions;
using Services.Contracts;

var builder = WebApplication.CreateBuilder(args); // prodda deðiþicek
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddControllers().AddApplicationPart(typeof(Presentation.Controllers.PatientController).Assembly);

builder.Services.ConfigureSwagger();
builder.Services.AddControllers();
builder.Services.CorsConfigure();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureSqlContext(builder.Configuration);
builder.Services.ConfigureRepositoryManager();
builder.Services.ConfigureServiceManager();
builder.Services.ConfigureRateLimiter();
builder.Services.ConfigureJWTToken(builder.Configuration);
builder.Services.ConfigureHangfire(builder.Configuration);
builder.Services.ConfigureHastaCagri();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient("Groq", c =>
{
    c.BaseAddress = new Uri("https://api.groq.com/openai/v1/");   
    c.Timeout = TimeSpan.FromSeconds(20);
});
builder.AddSerilogLogging();

var app = builder.Build();

app.UseCors("AllowAll");// prodda deðiþicek

app.UseHangfireDashboard("/hangfire");

RecurringJob.AddOrUpdate<IJobService>(
    "randevu-hatirlatma-mail",
    job => job.HatirlatmalariGonderAsync(),
    "0 6 * * *");
RecurringJob.AddOrUpdate<IJobService>(
    "doktor-calisma-plani"
    ,job=>job.DoktorGunlukProgramHatirlatmaGonderAsync(),
    "0 6 * * *");
RecurringJob.AddOrUpdate<IJobService>(
    "muayen-onayi-ver",
    job=>job.MuayeneOnayiVerilmemisKayitlariKapat(),
    "30 0 * * *");
RecurringJob.AddOrUpdate<IJobService>(
    "otomatik-muayene-olustur",
    job=>job.OtomatikMuayeneAc(),
    "30 0 * * *");
RecurringJob.AddOrUpdate<IJobService>(
    "taahütname-bilgilendirme",
    job => job.TaahütnameBilgilendirme(),
    "30 0 * * *");
RecurringJob.AddOrUpdate<IJobService>(
    "randevu-bekleyen-bilgilendirme",
    job => job.RandevuBekletenHastalariBildir(),
    "30 0 * * *");
RecurringJob.AddOrUpdate<IJobService>("randevu-ozel-mesaj-gonder",
    job=>job.RandevuOzelMesajGonder(), "30 0 * * *");
RecurringJob.AddOrUpdate<IJobService>("kirmizi-liste-ekle",
    job=>job.RandevuKýrmýzýListeyeEkleme(),"30 0 * * *");
RecurringJob.AddOrUpdate<IJobService>("kirmizi-liste-cikar",
    job => job.KirimiListeHastalarininDurumuKapatma(), "30 0 * * *");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseGlobalExceptionMiddleware();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseRateLimiter();

app.MapHastaCagriHub();
app.MapControllers().RequireRateLimiting("RateLimit");// bütün apilere rate limit uygulanacak
app.Run();
