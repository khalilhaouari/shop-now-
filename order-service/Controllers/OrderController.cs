using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers;

[ApiController]
[Route("api/orders")]
[AllowAnonymous]
public class OrderController : ControllerBase
{
    private readonly OrderApplicationService _service;

    public OrderController(OrderApplicationService service)
    {
        _service = service;
    }

    // ── READ ALL ──────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _service.GetAllOrdersAsync());

    // ── READ ONE ──────────────────────────────────────────────────────────────
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var order = await _service.GetOrderByIdAsync(id);
        return order is null ? NotFound() : Ok(order);
    }

    // ── READ BY USER ──────────────────────────────────────────────────────────
    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetByUser(string userId) =>
        Ok(await _service.GetOrdersByUserAsync(userId));

    // ── CREATE ────────────────────────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] OrderApplicationService.CreateOrderRequest request)
    {
        try
        {
            var order = await _service.CreateOrderAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── UPDATE (full) ─────────────────────────────────────────────────────────
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] OrderStatus status)
    {
        try
        {
            var order = await _service.UpdateOrderStatusAsync(id, status);
            return Ok(order);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // ── PATCH status ──────────────────────────────────────────────────────────
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> PatchStatus(Guid id, [FromBody] OrderStatus status)
    {
        try
        {
            var order = await _service.UpdateOrderStatusAsync(id, status);
            return Ok(order);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // ── DELETE ────────────────────────────────────────────────────────────────
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _service.DeleteOrderAsync(id);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
