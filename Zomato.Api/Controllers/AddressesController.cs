using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Zomato.Application.Addresses;

namespace Zomato.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "CustomerOnly")]
    public class AddressesController : ControllerBase
    {
        private readonly IAddressService _service;

        public AddressesController(IAddressService service)
        {
            _service = service;
        }

        // GET: /api/addresses
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<AddressResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> List(CancellationToken ct)
        {
            var userId = GetUserId();
            var list = await _service.ListAsync(userId, ct);
            return Ok(list);
        }

        // GET: /api/addresses/{id}
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken ct)
        {
            var userId = GetUserId();
            var res = await _service.GetByIdAsync(id, userId, ct);
            return res is null ? NotFound() : Ok(res);
        }

        // POST: /api/addresses
        [HttpPost]
        [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] AddressCreateRequest request, CancellationToken ct)
        {
            var userId = GetUserId();
            var created = await _service.CreateAsync(userId, request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // PUT: /api/addresses/{id}
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] AddressUpdateRequest request, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var updated = await _service.UpdateAsync(id, userId, request, ct);
                return Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        // DELETE: /api/addresses/{id}
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                await _service.DeleteAsync(id, userId, ct);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        private Guid GetUserId()
        {
            // Token contains sub and name; try sub first
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub")
                      ?? User.FindFirstValue(ClaimTypes.Name);

            return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
        }
    }
}
