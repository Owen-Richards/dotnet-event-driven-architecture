using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Commands;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Mappings;
using OrderService.Domain.Entities;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Interfaces;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Handlers;

/// <summary>
/// Handler for CreateOrderCommand.
/// </summary>
public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        ICacheService cacheService,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Creating order for customer {CustomerId}", request.CustomerId);

            // Create value objects
            var customerId = CustomerId.Create(request.CustomerId);
            var shippingAddress = Address.Create(
                request.ShippingAddress.Street,
                request.ShippingAddress.City,
                request.ShippingAddress.State,
                request.ShippingAddress.Country,
                request.ShippingAddress.ZipCode);

            Address? billingAddress = null;
            if (request.BillingAddress != null)
            {
                billingAddress = Address.Create(
                    request.BillingAddress.Street,
                    request.BillingAddress.City,
                    request.BillingAddress.State,
                    request.BillingAddress.Country,
                    request.BillingAddress.ZipCode);
            }

            // Create order
            var order = Order.Create(customerId, shippingAddress, billingAddress, request.Notes);

            // Add items
            foreach (var item in request.Items)
            {
                var unitPrice = Money.Create(item.UnitPrice);
                order.AddItem(item.ProductId, item.ProductName, unitPrice, item.Quantity);
            }

            // Submit order (this raises the OrderCreated domain event)
            order.Submit();

            // Persist
            await _unitOfWork.Orders.AddAsync(order, cancellationToken);
            // Publish before saving: the outbox stores events in the same transaction as the order.
            await _eventPublisher.PublishManyAsync(order.DomainEvents, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            order.ClearDomainEvents();

            // Invalidate cache
            await _cacheService.RemoveByPatternAsync($"orders:customer:{request.CustomerId}:*", cancellationToken);

            _logger.LogInformation(
                "Order {OrderNumber} created successfully for customer {CustomerId}",
                order.OrderNumber, request.CustomerId);

            return Result.Success(order.ToDto());
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain error creating order: {Message}", ex.Message);
            return Result.Failure<OrderDto>(ex.Message, ex.Code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order for customer {CustomerId}", request.CustomerId);
            return Result.Failure<OrderDto>("An error occurred while creating the order", "INTERNAL_ERROR");
        }
    }
}
