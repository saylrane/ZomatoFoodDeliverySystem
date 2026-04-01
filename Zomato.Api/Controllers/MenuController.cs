using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Zomato.Application.Menu;

namespace Zomato.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MenuController : ControllerBase
    {
        private readonly IMenuService _service;

        public MenuController(IMenuService service)
        {
            _service = service;
        }

        // -------------------------
        // Public (browse)
        // -------------------------

        // GET: /api/menu/{restaurantId}
        [HttpGet("{restaurantId:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(MenuResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMenu([FromRoute] Guid restaurantId, CancellationToken ct)
        {
            var menu = await _service.GetMenuAsync(restaurantId, ct);
            return Ok(menu);
        }

        // GET: /api/menu/items/{itemId}
        [HttpGet("items/{itemId:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetItem([FromRoute] Guid itemId, CancellationToken ct)
        {
            var item = await _service.GetItemAsync(itemId, ct);
            return item is null ? NotFound() : Ok(item);
        }

        // -------------------------
        // Categories (owner/admin)
        // -------------------------

        // POST: /api/menu/{restaurantId}/categories
        [HttpPost("{restaurantId:guid}/categories")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreateCategory([FromRoute] Guid restaurantId, [FromBody] CategoryCreateRequest req, CancellationToken ct)
        {
            var (userId, isAdmin) = GetCaller();
            var created = await _service.CreateCategoryAsync(restaurantId, req, userId, isAdmin, ct);
            return CreatedAtAction(nameof(GetMenu), new { restaurantId }, created);
        }

        // PUT: /api/menu/categories/{categoryId}
        [HttpPut("categories/{categoryId:guid}")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateCategory([FromRoute] Guid categoryId, [FromBody] CategoryUpdateRequest req, CancellationToken ct)
        {
            try
            {
                var (userId, isAdmin) = GetCaller();
                var updated = await _service.UpdateCategoryAsync(categoryId, req, userId, isAdmin, ct);
                return Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        // DELETE: /api/menu/categories/{categoryId}
        [HttpDelete("categories/{categoryId:guid}")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteCategory([FromRoute] Guid categoryId, CancellationToken ct)
        {
            try
            {
                var (userId, isAdmin) = GetCaller();
                await _service.DeleteCategoryAsync(categoryId, userId, isAdmin, ct);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        // -------------------------
        // Items (owner/admin)
        // -------------------------

        // POST: /api/menu/{restaurantId}/items
        [HttpPost("{restaurantId:guid}/items")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreateItem([FromRoute] Guid restaurantId, [FromBody] ItemCreateRequest req, CancellationToken ct)
        {
            try
            {
                var (userId, isAdmin) = GetCaller();
                var created = await _service.CreateItemAsync(restaurantId, req, userId, isAdmin, ct);
                return CreatedAtAction(nameof(GetItem), new { itemId = created.Id }, created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        // PUT: /api/menu/items/{itemId}
        [HttpPut("items/{itemId:guid}")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateItem([FromRoute] Guid itemId, [FromBody] ItemUpdateRequest req, CancellationToken ct)
        {
            try
            {
                var (userId, isAdmin) = GetCaller();
                var updated = await _service.UpdateItemAsync(itemId, req, userId, isAdmin, ct);
                return Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        // DELETE: /api/menu/items/{itemId}
        [HttpDelete("items/{itemId:guid}")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteItem([FromRoute] Guid itemId, CancellationToken ct)
        {
            try
            {
                var (userId, isAdmin) = GetCaller();
                await _service.DeleteItemAsync(itemId, userId, isAdmin, ct);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        // PATCH: /api/menu/items/{itemId}/availability?isAvailable=true
        [HttpPatch("items/{itemId:guid}/availability")]
        [Authorize(Policy = "RestaurantOnly")]
        [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ToggleAvailability([FromRoute] Guid itemId, [FromQuery] bool isAvailable, CancellationToken ct)
        {
            try
            {
                var (userId, isAdmin) = GetCaller();
                var updated = await _service.ToggleItemAvailabilityAsync(itemId, isAvailable, userId, isAdmin, ct);
                return Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        private (Guid userId, bool isAdmin) GetCaller()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub")
                      ?? User.FindFirstValue(ClaimTypes.Name);

            var userId = Guid.TryParse(sub, out var id) ? id : Guid.Empty;
            var isAdmin = User.IsInRole("Admin");
            return (userId, isAdmin);
        }
    }
}
