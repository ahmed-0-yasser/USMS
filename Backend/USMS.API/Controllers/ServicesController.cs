using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;
using USMS.Core.DTOs.Catalog;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Service catalog and service information. Students see only active services;
    /// the Admin sees and manages all of them (SRS sections 4.2 and 4.3).
    /// </summary>
    [Route("api/services")]
    [Authorize]
    public class ServicesController : ApiControllerBase
    {
        private readonly ICatalogService _catalog;

        /// <summary>Creates the controller.</summary>
        /// <param name="catalog">The catalog service.</param>
        public ServicesController(ICatalogService catalog)
        {
            _catalog = catalog;
        }

        private bool IsAdmin => User.IsInRole(Roles.Admin);

        /// <summary>Lists services. Inactive services are returned to Admins only.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _catalog.GetServicesAsync(IsAdmin));

        /// <summary>Gets one service.</summary>
        /// <param name="id">The service id.</param>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id) => ToResponse(await _catalog.GetServiceAsync(id, IsAdmin));

        /// <summary>Gets the description, eligibility, required documents and instructions of a service (FR-016).</summary>
        /// <param name="id">The service id.</param>
        [HttpGet("{id:int}/information")]
        public async Task<IActionResult> GetInformation(int id) =>
            ToResponse(await _catalog.GetInformationAsync(id, IsAdmin));

        /// <summary>Creates or replaces the information of a service (Admin only, FR-018).</summary>
        /// <param name="id">The service id.</param>
        /// <param name="dto">The new information.</param>
        [HttpPut("{id:int}/information")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> UpdateInformation(int id, [FromBody] ServiceInfoDto dto) =>
            ToResponse(await _catalog.UpdateInformationAsync(id, dto));

        /// <summary>Creates a service (Admin only).</summary>
        /// <param name="dto">The service data.</param>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create([FromBody] UpsertServiceDto dto) =>
            ToResponse(await _catalog.CreateServiceAsync(dto));

        /// <summary>Updates a service, including activation (Admin only).</summary>
        /// <param name="id">The service id.</param>
        /// <param name="dto">The new service data.</param>
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] UpsertServiceDto dto) =>
            ToResponse(await _catalog.UpdateServiceAsync(id, dto));
    }
}
