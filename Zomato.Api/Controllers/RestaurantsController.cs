using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Zomato.Application.Restaurants;

namespace Zomato.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RestaurantsController : ControllerBase
    {
        private readonly IRestaurantService _service;

        public RestaurantsController(IRestaurantService service)
        {
            _service = service;
        }

        // POST: /api/restaurants
        // Restaurant owner or Admin can create (onboard) a restaurant
        [HttpPost]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(RestaurantResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Create([FromBody] RestaurantCreateRequest request, CancellationToken ct)
        {
            // OwnerUserId should match current user (unless Admin creating on behalf)
            var userId = GetUserId();
            var isAdmin = User.IsInRole("Admin");

            if (!isAdmin)
            {
                if (request.OwnerUserId == Guid.Empty)
                    request.OwnerUserId = userId;
                else if (request.OwnerUserId != userId)
                    return Forbid();
            }

            var created = await _service.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // PUT: /api/restaurants/{id}
        // Only owner or Admin can update
        [HttpPut("{id:guid}")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(RestaurantResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] RestaurantUpdateRequest request, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var isAdmin = User.IsInRole("Admin");
                var updated = await _service.UpdateAsync(id, request, userId, isAdmin, ct);
                return Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // GET: /api/restaurants/{id}
        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(RestaurantResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken ct)
        {
            var r = await _service.GetByIdAsync(id, ct);
            return r is null ? NotFound() : Ok(r);
        }

        // GET: /api/restaurants?keyword=&cuisine=&city=&isOpen=&minRating=&minOrderFrom=&minOrderTo=&pageNumber=&pageSize=&sortBy=&sortDir=
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PagedResult<RestaurantResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Search([FromQuery] RestaurantSearchRequest request, CancellationToken ct)
        {
            var result = await _service.SearchAsync(request, ct);
            return Ok(result);
        }

        private Guid GetUserId()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) 
                      ?? User.FindFirstValue(ClaimTypes.Name) // fallback
                      ?? User.FindFirstValue("sub");
            return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
        }
    }
}
