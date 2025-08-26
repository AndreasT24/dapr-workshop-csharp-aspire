using PizzaOrder.Models;
using System.Text.Json;
using Dapr.Client;


namespace PizzaOrder.Services;

public interface IOrderStateService
{
    Task<Order> UpdateOrderStateAsync(Order order);
    Task<Order?> GetOrderAsync(string orderId);
    Task<string?> DeleteOrderAsync(string orderId);
}

public class OrderStateService : IOrderStateService
{
    private readonly DaprClient _daprClient;

    private readonly ILogger<OrderStateService> _logger;
    private readonly string STORE_NAME = "pizzastatestore";

    public OrderStateService(ILogger<OrderStateService> logger)
    {
        _logger = logger;
    }

    public OrderStateService(DaprClient daprClient,  ILogger<OrderStateService> logger)
    {
        _daprClient = daprClient;
        _logger = logger;
    }

    public async Task<Order> UpdateOrderStateAsync(Order order)
    {
        try
        {
            var statekey = $"order_{order.OrderId}";
            // try to get existing state
            var existingState = await _daprClient.GetStateAsync<Order>(STORE_NAME, statekey);
            if ( existingState != null)
            {
                //merge new data with exstisting data
                order = MergeOrderStates(existingState, order);   
            }
            // save updated state
            await _daprClient.SaveStateAsync(STORE_NAME, statekey, order);
            _logger.LogInformation("Updated state for oder {OrderId} - Status: {Status}", order.OrderId, order.Status);
            return order;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating state for oder {OrderId}", order.OrderId);
            throw;
        }

    }
    public async Task<Order?> GetOrderAsync(string orderId)
    {
        try
        {
            //get order from state store by order ID
            var statekey = $"order_{orderId}";
            var order = await _daprClient.GetStateAsync<Order>(STORE_NAME, statekey);

            if ( order != null )
            {
                _logger.LogWarning("Order {OrderId} not found", orderId);
                return null;
            }
            return order;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", orderId);
            throw; 
        }
           
    }

    public async Task<string?> DeleteOrderAsync(string orderId)
    {
       try
        {
            var statekey = $"order_{orderId}";

            //Tries to delete order from state store
            await _daprClient.DeleteStateAsync(STORE_NAME, statekey);
            _logger.LogInformation("Deleted state order for order {orderId}", orderId);
            return orderId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting order {orderId}", orderId);
            throw;
        }
    }

    private Order MergeOrderStates(Order existing, Order update)
    {
        // Preserve important fields from existing state
        update.Customer = update.Customer ?? existing.Customer;
        update.PizzaType = update.PizzaType ?? existing.PizzaType;
        update.Size = update.Size ?? existing.Size;
        
        return update;
    }

}