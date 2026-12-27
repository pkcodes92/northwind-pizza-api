// <copyright file="OrderController.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

namespace NorthwindPizza.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using NorthwindPizza.Api.DAL.Models;
using NorthwindPizza.Api.DAL.Repository.Interfaces;
using NorthwindPizza.Api.DTO.Request;
using NorthwindPizza.Api.DTO.Response;
using NorthwindPizza.Api.Services.Interfaces;

/// <summary>
/// This class contains all the relevant endpoints for the Order entity.
/// </summary>
/// <remarks>
/// DONE: Implement the endpoint of POST /api/orders
/// DONE: Implement the endpoint of GET /api/orders/{id}
/// DONE: Implement the endpoint of PATCH /api/orders/{id}/status.
/// </remarks>
/// <param name="logger">The relevant logging mechanism injection.</param>
/// <param name="orderRepo">The necessary order repository injection.</param>
/// <param name="orderSvc">The relevant order service injection.</param>
/// <param name="orderItemRepo">The relevant order item repository injection.</param>
/// <param name="orderStatusRepo">The relevant order status repository injection.</param>
/// <param name="customerRepo">The customer repository injection.</param>
/// <param name="pizzaRepo">The relevant pizza repository injection.</param>
[ApiController]
[Tags("Orders")]
[Route("api/orders")]
public class OrderController(
    ILogger<OrderController> logger,
    IOrderRepository orderRepo,
    IOrderService orderSvc,
    IOrderItemRepository orderItemRepo,
    IOrderStatusRepository orderStatusRepo,
    ICustomerRepository customerRepo,
    IPizzaRepository pizzaRepo) : ControllerBase
{
    private readonly ILogger<OrderController> logger = logger;

    private readonly IOrderRepository orderRepo = orderRepo;

    private readonly IOrderService orderSvc = orderSvc;

    private readonly IOrderItemRepository orderItemRepo = orderItemRepo;

    private readonly IOrderStatusRepository orderStatusRepo = orderStatusRepo;

    private readonly ICustomerRepository customerRepo = customerRepo;

    private readonly IPizzaRepository pizzaRepo = pizzaRepo;

    /// <summary>
    /// This endpoint will get all of the various orders from the database.
    /// </summary>
    /// <returns>
    /// A unit of execution that contains a type of <see cref="ActionResult{TValue}"/> that contains a type of
    /// <see cref="GetOrdersResponse"/>.
    /// </returns>
    [HttpGet]
    public async Task<ActionResult<GetOrdersResponse>> GetOrdersAsync()
    {
        this.logger.LogInformation("Getting all the orders");

        var orders = await this.orderRepo.GetOrdersAsync();

        var dtoOrders = new List<DTO.Models.Order>();

        foreach (var item in orders)
        {
            var dbCustomer = await this.customerRepo.GetCustomerAsync(item.CustomerId);

            var dbOrderStatus = await this.orderStatusRepo.GetOrderStatusAsync(item.OrderStatusId);

            dtoOrders.Add(item.ToDto(dbOrderStatus, dbCustomer!));
        }

        return this.StatusCode(StatusCodes.Status200OK, new GetOrdersResponse
        {
            Orders = dtoOrders,
        });
    }

    /// <summary>
    /// This endpoint will creating a new order and saving it to the database.
    /// </summary>
    /// <param name="request">The new order information to be saved.</param>
    /// <returns>
    /// A unit of execution that contains a type of <see cref="ActionResult{TValue}"/> which contains a type of
    /// <see cref="CreateOrderResponse"/>.
    /// </returns>
    [HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> CreateOrderAsync([FromBody] CreateOrderRequest request)
    {
        this.logger.LogInformation("Creating a new order");

        var createdOrder = await this.orderSvc.CreateOrderAsync(request);

        var orderItems = await this.orderItemRepo.GetOrderItemsAsync(createdOrder!.Id);

        createdOrder.Items = orderItems.Select(x => x.ToDto()).ToList();

        return this.StatusCode(StatusCodes.Status201Created, new CreateOrderResponse
        {
            Order = createdOrder!,
        });
    }

    /// <summary>
    /// This endpoint will retrieve a single order from the database.
    /// </summary>
    /// <param name="id">The primary key of the order entity.</param>
    /// <returns>
    /// A unit of execution that contains a type of <see cref="ActionResult{TValue}"/> that contains a type of
    /// <see cref="GetOrderResponse"/>.
    /// </returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(GetOrderResponse), StatusCodes.Status200OK, Description = "The response when getting a single order")]
    public async Task<ActionResult<GetOrderResponse>> GetOrderAsync([FromRoute] int id)
    {
        this.logger.LogInformation("Getting the order by the ID");

        var dbOrder = await this.orderRepo.GetOrderAsync(id);

        if (dbOrder is not null)
        {
            var dbOrderItems = await this.orderItemRepo.GetOrderItemsAsync(dbOrder.OrderId);

            var dbOrderStatus = await this.orderStatusRepo.GetOrderStatusAsync(dbOrder.OrderStatusId);

            var dbCustomer = await this.customerRepo.GetCustomerAsync(dbOrder.CustomerId);

            var orderItems = new List<DTO.Models.OrderItem>();

            foreach (var item in dbOrderItems)
            {
                var dbPizza = await this.pizzaRepo.GetPizzaAsync(item.PizzaId);

                orderItems.Add(item.ToDto(dbPizza));
            }

            var order = dbOrder.ToDto(dbOrderStatus, dbCustomer!);

            order.Items = orderItems;

            return this.StatusCode(StatusCodes.Status200OK, new GetOrderResponse
            {
                Order = order,
            });
        }

        return this.StatusCode(StatusCodes.Status404NotFound, new ErrorResponse
        {
            StatusCode = StatusCodes.Status404NotFound,
            Message = "The order cannot be found!",
            TraceId = this.HttpContext.TraceIdentifier,
        });
    }

    /// <summary>
    /// This endpoint will patch the relevant status of an existing order.
    /// </summary>
    /// <param name="id">The primary key of the order to update.</param>
    /// <param name="request">The relevant order for which the status is to be updated.</param>
    /// <returns>
    /// A unit of execution that contains a type of <see cref="ActionResult{TValue}"/> that contains a type of
    /// <see cref="PatchOrderResponse"/>.
    /// </returns>
    [HttpPatch("{id}/status")]
    public async Task<ActionResult<PatchOrderResponse>> PatchOrderAsync(
        [FromRoute] int id,
        [FromBody] PatchOrderRequest request)
    {
        this.logger.LogInformation("Patching the order by updating the status");

        var dbOrder = await this.orderRepo.GetOrderAsync(id);

        if (dbOrder is not null)
        {
            var dbOrderStatus = await this.orderStatusRepo.GetOrderStatusAsync(request.StatusId);

            if (dbOrderStatus is not null)
            {
                dbOrder.OrderStatusId = dbOrderStatus.OrderStatusId;

                var dbUpdatedOrder = await this.orderRepo.UpdateOrderAsync(dbOrder);

                if (dbUpdatedOrder is not null)
                {
                    var dbCustomer = await this.customerRepo.GetCustomerAsync(dbUpdatedOrder.CustomerId);

                    var updatedOrder = dbUpdatedOrder!.ToDto(dbOrderStatus, dbCustomer!);

                    return this.StatusCode(StatusCodes.Status200OK, new PatchOrderResponse
                    {
                        Order = updatedOrder,
                    });
                }

                return this.StatusCode(StatusCodes.Status422UnprocessableEntity, new ErrorResponse
                {
                    StatusCode = StatusCodes.Status422UnprocessableEntity,
                    Message = "The order cannot be updated!",
                    TraceId = this.HttpContext.TraceIdentifier,
                });
            }

            return this.StatusCode(StatusCodes.Status404NotFound, new ErrorResponse
            {
                StatusCode = StatusCodes.Status404NotFound,
                Message = "The order status cannot be found!",
                TraceId = this.HttpContext.TraceIdentifier,
            });
        }

        return this.StatusCode(StatusCodes.Status404NotFound, new ErrorResponse
        {
            StatusCode = StatusCodes.Status404NotFound,
            Message = "The order cannot be found!",
            TraceId = this.HttpContext.TraceIdentifier,
        });
    }
}
