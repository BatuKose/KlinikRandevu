using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Contracts
{
    public interface IServiceManager
    {
        IPatientService PatientService { get; }
        IMuayeneService MuayeneService { get; }
        ISistemParametreService SistemParametreService { get; }
        IEmailService EmailService { get; }
        IAuthService AuthenticationService { get; }
        IUserLogService UserLogService { get; }
        IUserYetkiService UserYetkiService { get; }
        INagerDateService NagerDateService { get; }
        ITwilioSmsManager TwilioSmsManager { get; }
        IIcdApiManager IcdApiManager { get; }
        IJobService jobService { get; }
        IRaporlamaService RaporlamaService { get; }
        IHastaPanelService HastaPanelService { get; }
        AiService AiService { get; }
        IHastaCagriService HastaCagriService { get; }
    }
}
