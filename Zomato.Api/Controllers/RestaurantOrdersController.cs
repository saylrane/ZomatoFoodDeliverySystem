using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Zomato.Application.Orders;

namespace Zomato.Api.Controllers
{
    [ApiController]
    [Route("api/restaurant-orders")]
    [Authorize(Policy = "RestaurantOnly")]
    public class RestaurantOrdersController : ControllerBase
    {
        private readonly IOrderService _service;

        public RestaurantOrdersController(IOrderService service)
        {
            _service = service;
        }

        // GET: /api/restaurant-orders?restaurantId={id}&pageNumber=&pageSize=&status=
        [HttpGet]
        [ProducesResponseType(typeof(PagedOrders), StatusCodes.Status200OK)]
        public async Task<IActionResult> List([FromQuery] Guid restaurantId, [FromQuery] OrderSearchRequest request, CancellationToken ct)
        {
            var (ownerId, isAdmin) = GetCaller();
            var page = await _service.ListForRestaurantAsync(ownerId, isAdmin, restaurantId, request, ct);
            return Ok(page);
        }

        // GET: /api/restaurant-orders/{orderId}
        [HttpGet("{orderId:guid}")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get([FromRoute] Guid orderId, CancellationToken ct)
        {
            var (ownerId, isAdmin) = GetCaller();
            var detail = await _service.GetByIdForRestaurantAsync(ownerId, isAdmin, orderId, ct);
            return detail is null ? NotFound() : Ok(detail);
        }

        // POST: /api/restaurant-orders/{orderId}/accept
        [HttpPost("{orderId:guid}/accept")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Accept([FromRoute] Guid orderId, CancellationToken ct)
        {
            try
            {
                var (ownerId, isAdmin) = GetCaller();
                var detail = await _service.AcceptAsync(ownerId, isAdmin, orderId, ct);
                return Ok(detail);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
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

        // POST: /api/restaurant-orders/{orderId}/reject
        [HttpPost("{orderId:guid}/reject")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Reject([FromRoute] Guid orderId, [FromBody] RejectOrderRequest request, CancellationToken ct)
        {
            try
            {
                var (ownerId, isAdmin) = GetCaller();
                var detail = await _service.RejectAsync(ownerId, isAdmin, orderId, request, ct);
                return Ok(detail);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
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

        // POST: /api/restaurant-orders/{orderId}/preparing
        [HttpPost("{orderId:guid}/preparing")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Preparing([FromRoute] Guid orderId, CancellationToken ct)
        {
            try
            {
                var (ownerId, isAdmin) = GetCaller();
                var detail = await _service.MarkPreparingAsync(ownerId, isAdmin, orderId, ct);
                return Ok(detail);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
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

        // POST: /api/restaurant-orders/{orderId}/ready
        [HttpPost("{orderId:guid}/ready")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Ready([FromRoute] Guid orderId, CancellationToken ct)
        {
            try
            {
                var (ownerId, isAdmin) = GetCaller();
                var detail = await _service.MarkReadyAsync(ownerId, isAdmin, orderId, ct);
                return Ok(detail);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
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

        // POST: /api/restaurant-orders/{orderId}/complete
        [HttpPost("{orderId:guid}/complete")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Complete([FromRoute] Guid orderId, CancellationToken ct)
        {
            try
            {
                var (ownerId, isAdmin) = GetCaller();
                var detail = await _service.MarkCompletedAsync(ownerId, isAdmin, orderId, ct);
                return Ok(detail);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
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

        private (Guid ownerId, bool isAdmin) GetCaller()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub")
                      ?? User.FindFirstValue(ClaimTypes.Name);
            var ownerId = Guid.TryParse(sub, out var id) ? id : Guid.Empty;
            var isAdmin = User.IsInRole("Admin");
            return (ownerId, isAdmin);
        }
    }
}
