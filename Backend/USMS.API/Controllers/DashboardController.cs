using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Operational indicators for Manager and Admin (SRS section 4.8).
    /// </summary>
    [Route("api/dashboard")]
    [Authorize(Roles = Roles.Manager + "," + Roles.Admin)]
    public class DashboardController : ApiControllerBase
    {
        private readonly IDashboardService _dashboard;

        /// <summary>Creates the controller.</summary>
        /// <param name="dashboard">The dashboard service.</param>
        public DashboardController(IDashboardService dashboard)
        {
            _dashboard = dashboard;
        }

        /// <summary>Returns indicators calculated from the current database records.</summary>
        [HttpGet]
        public async Task<IActionResult> Get() => Ok(await _dashboard.GetAsync());
    }
}
