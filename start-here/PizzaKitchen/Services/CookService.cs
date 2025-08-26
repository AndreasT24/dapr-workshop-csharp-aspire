using PizzaKitchen.Models;
using Dapr.Client;

namespace PizzaKitchen.Services;

public interface ICookService
{
    Task<Order> CookPizzaAsync(Order order);
}

public class CookService : ICookService
{
    private readonly ILogger<CookService> _logger;
    private readonly DaprClient _daprClient;

    private const string PUBSUB_NAME = "pizzapubsub";
    private const string TOPIC_NAME = "orders";

    public CookService(DaprClient daprCLient, ILogger<CookService> logger)
    {
        _logger = logger;
        _daprClient = daprCLient;
    }

    public async Task<Order> CookPizzaAsync(Order order)
    {
        // Define the stages of cooking
        var stages = new (string Status, int Duration)[]
        {
            ("cooking_preparing_ingredients", 2),
            ("cooking_making_dough", 3),
            ("cooking_adding_toppings", 2),
            ("cooking_baking", 5),
            ("cooking_quality_check", 1)
        };

        try
        {
            // Process each stage
            foreach (var (status, duration) in stages)
            {
                order.Status = status;
                _logger.LogInformation("Order {OrderId} - {Status}", order.OrderId, status);

                await _daprClient.PublishEventAsync(PUBSUB_NAME, TOPIC_NAME, order);
                await Task.Delay(TimeSpan.FromSeconds(duration));
            }

            // Mark as cooked
            order.Status = "cooked";
            await _daprClient.PublishEventAsync(PUBSUB_NAME, TOPIC_NAME, order);
            return order;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cooking order {OrderId}", order.OrderId);

            // Mark as failed and save error message
            order.Status = "cooking_failed";
            order.Error = ex.Message;
            await _daprClient.PublishEventAsync(PUBSUB_NAME,TOPIC_NAME, order);
            return order;
        }
    }
}
