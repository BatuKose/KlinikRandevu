using Entities.Data_Transfer_Objects.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Contracts;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("Authentication")]
    // [EnableRateLimiting("RateLimit")]
    public class AuthenticationController:ControllerBase
    {
        private readonly IServiceManager _ServiceManager;

        public AuthenticationController(IServiceManager ıserviceManager)
        {
            _ServiceManager=ıserviceManager;
        }
        [AllowAnonymous]
        [HttpPost("hastakayit/dogrulama-kodu")]
        public async Task<IActionResult> HastaKayitDogrulamaKoduGonder([FromBody] HastaKayitDTO kayit)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _ServiceManager.AuthenticationService.HastaKayitDogrulamaKoduGonderAsync(kayit);
            return Ok(result);
        }
        [AllowAnonymous]
        [HttpPost("hastakayit")]
        public async Task<IActionResult> HastaKayitOl([FromBody] HastaKayitDTO kayit)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _ServiceManager.AuthenticationService.HastaKayitOlAsync(kayit);
            return Ok(result);
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO login)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _ServiceManager.AuthenticationService.Login(login);
            return Ok(result);
        }
        [HttpPost("Hastalogin")]
        public async Task<IActionResult> HastaLogin([FromBody] HastaLoginDTO login)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _ServiceManager.AuthenticationService.HastaLogin(login);
            return Ok(result);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDTO request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _ServiceManager.AuthenticationService.RefreshTokenAsync(request.RefreshToken);
            return Ok(result);
        }
    }
}
