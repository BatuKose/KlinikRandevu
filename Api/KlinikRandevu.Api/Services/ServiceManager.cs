using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Repositories.Contracts;
using Repositories.EFCore;
using Services.Contracts;
namespace Services
{
    public class ServiceManager : IServiceManager
    {
        private readonly Lazy<IPatientService> _patientService;
        private readonly Lazy<IMuayeneService> _MuayeneService;
        private readonly Lazy<ISistemParametreService> _sistemParametreService;
        private readonly Lazy<IEmailService> _mailService;
        private readonly Lazy<IAuthService> _authenticationService;
        private readonly Lazy<IUserLogService> _userLogService;
        private readonly Lazy<IUserYetkiService> _userYetkiService;
        private readonly Lazy<INagerDateService> _nagerDateService;
        private readonly Lazy<ITwilioSmsManager> _twilioSmsManager;
        private readonly Lazy<IIcdApiManager> _IcdApiManager;
        private readonly Lazy<IJobService> _jobService;
        private readonly Lazy<IRaporlamaService> _raporlamaService;
        private readonly Lazy<IHastaPanelService> _hastaPanelService;
        private readonly Lazy<AiService> _aiService;
        private readonly Lazy<IHastaCagriService> _hastaCagriService;

        public ServiceManager(
            IRepositoryManager repositoryManager,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<MuayeneManager> muayeneLogger,
            IHttpContextAccessor httpContextAccessor,
            IHttpClientFactory httpClientFactory,
            ILogger<TwilioSmsManager> TwilioLogger,
            ILogger<IcdApiManager> IcdApiLogger,
            ILogger<JobManger> jobLogger,
            ILogger<EmailManager> MailLogger,
            ILogger<RaporlamaManager> RaporlamaLogger,
            RepositoryContext context,
            ICagriYayinci cagriYayinci
            )
        {
            _mailService = new Lazy<IEmailService>(() =>
                new EmailManager(configuration,MailLogger, repositoryManager));
            _patientService = new Lazy<IPatientService>(() =>
                new PatientManager(repositoryManager));
            _MuayeneService = new Lazy<IMuayeneService>(() =>
                new MuayeneManager(repositoryManager, muayeneLogger, _mailService.Value, cache, _twilioSmsManager.Value, _IcdApiManager.Value, httpContextAccessor));
            _sistemParametreService = new Lazy<ISistemParametreService>(() =>
                new SistemParametreServiceManager(repositoryManager, cache, httpContextAccessor));
            _authenticationService= new Lazy<IAuthService>(() =>
                new AuthenticationManager(repositoryManager, configuration, httpContextAccessor, cache, _sistemParametreService.Value, _twilioSmsManager.Value));
            _userLogService= new Lazy<IUserLogService>(() => new UserLogManager(repositoryManager));
            _userYetkiService= new Lazy<IUserYetkiService>(() => new UserYetkiManager(repositoryManager, cache));
            _nagerDateService = new Lazy<INagerDateService>(() => new NagerDateManager(repositoryManager, httpClientFactory));
            _twilioSmsManager= new Lazy<ITwilioSmsManager>(() => new TwilioSmsManager(configuration, TwilioLogger, context));
            _IcdApiManager=new Lazy<IIcdApiManager>(() => new IcdApiManager(configuration, httpClientFactory, IcdApiLogger, repositoryManager));
            _jobService = new Lazy<IJobService>(() =>
                new JobManger(repositoryManager, _mailService.Value, _twilioSmsManager.Value, jobLogger, httpClientFactory));
            _raporlamaService= new Lazy<IRaporlamaService>(()=>new RaporlamaManager(repositoryManager, cache, RaporlamaLogger));
            _hastaPanelService = new Lazy<IHastaPanelService>(() =>
                new HastaPanelManager(repositoryManager, _MuayeneService.Value, _sistemParametreService.Value, _patientService.Value, httpContextAccessor));
            _aiService= new Lazy<AiService>(()=>new AiManager(repositoryManager, httpClientFactory));
            _hastaCagriService = new Lazy<IHastaCagriService>(() =>
                new HastaCagriManager(repositoryManager, cagriYayinci, httpContextAccessor));
        }
        public IPatientService PatientService => _patientService.Value;
        public IMuayeneService MuayeneService => _MuayeneService.Value;
        public ISistemParametreService SistemParametreService => _sistemParametreService.Value;
        public IEmailService EmailService => _mailService.Value;
        public IAuthService AuthenticationService => _authenticationService.Value;
        public IUserLogService UserLogService => _userLogService.Value;
        public IUserYetkiService UserYetkiService => _userYetkiService.Value;
        public INagerDateService NagerDateService => _nagerDateService.Value;
        public ITwilioSmsManager TwilioSmsManager => _twilioSmsManager.Value;
        public IIcdApiManager IcdApiManager => _IcdApiManager.Value;
        public IJobService jobService => _jobService.Value;     
        public IRaporlamaService RaporlamaService => _raporlamaService.Value;
        public IHastaPanelService HastaPanelService => _hastaPanelService.Value;
        public AiService AiService => _aiService.Value;
        public IHastaCagriService HastaCagriService => _hastaCagriService.Value;
    }
}