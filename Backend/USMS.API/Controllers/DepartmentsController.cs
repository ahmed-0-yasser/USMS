using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;
using USMS.Core.DTOs.Catalog;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Departments (FR-006). Any signed-in user can list them (staff need them to assign complaints);
    /// only the Admin can change them.
    /// </summary>
    [Route("api/departments")]
    [Authorize]
    public class DepartmentsController : ApiControllerBase
    {
        private readonly ICatalogService _catalog;

        /// <summary>Creates the controller.</summary>
        /// <param name="catalog">The catalog service.</param>
        public DepartmentsController(ICatalogService catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Lists all departments.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _catalog.GetDepartmentsAsync());

        /// <summary>Creates a department (Admin only).</summary>
        /// <param name="dto">The department data.</param>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create([FromBody] UpsertDepartmentDto dto) =>
            ToResponse(await _catalog.CreateDepartmentAsync(dto));

        /// <summary>Updates or deactivates a department (Admin only).</summary>
        /// <param name="id">The department id.</param>
        /// <param name="dto">The new department data.</param>
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] UpsertDepartmentDto dto) =>
            ToResponse(await _catalog.UpdateDepartmentAsync(id, dto));
    }
}
