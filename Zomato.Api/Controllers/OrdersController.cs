using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Zomato.Application.Orders;

namespace Zomato.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "CustomerOnly")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _service;

        public OrdersController(IOrderService service)
        {
            _service = service;
        }

        // POST: /api/orders/place
        [HttpPost("place")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Place([FromBody] PlaceOrderRequest request, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var detail = await _service.PlaceAsync(userId, request, ct);
                return CreatedAtAction(nameof(GetById), new { id = detail.Id }, detail);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        // GET: /api/orders/{id}
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken ct)
        {
            var userId = GetUserId();
            var detail = await _service.GetByIdForCustomerAsync(userId, id, ct);
            return detail is null ? NotFound() : Ok(detail);
        }

        // GET: /api/orders
        [HttpGet]
        [ProducesResponseType(typeof(PagedOrders), StatusCodes.Status200OK)]
        public async Task<IActionResult> List([FromQuery] OrderSearchRequest request, CancellationToken ct)
        {
            var userId = GetUserId();
            var page = await _service.ListForCustomerAsync(userId, request, ct);
            return Ok(page);
        }

        // POST: /api/orders/{id}/cancel
        [HttpPost("{id:guid}/cancel")]
        [ProducesResponseType(typeof(OrderDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Cancel([FromRoute] Guid id, [FromBody] CancelOrderRequest request, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var detail = await _service.CancelAsync(userId, id, request, ct);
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

        private Guid GetUserId()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub")
                      ?? User.FindFirstValue(ClaimTypes.Name);
            return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
        }
    }
}
