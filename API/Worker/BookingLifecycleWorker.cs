using BLL.Interfaces;

namespace API.Worker
{
    public class BookingLifecycleWorker : BackgroundService
    {   
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BookingLifecycleWorker> _logger;

        public BookingLifecycleWorker(IServiceScopeFactory scopeFactory,
            ILogger<BookingLifecycleWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while(!stoppingToken.IsCancellationRequested)
            {
                DateTime now = DateTime.Now;
                DateTime next = now.Date.AddDays(1);
                TimeSpan delay = next - DateTime.Now;

                try
                {
                    await Task.Delay(delay, stoppingToken);

                    using IServiceScope scope = _scopeFactory.CreateScope();
                    IBookingService bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();

                    await this.ExecuteOnceAsync(stoppingToken, bookingService, DateOnly.FromDateTime(now));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, ex.Message);
                }
            }
        }

        private async Task ExecuteOnceAsync(CancellationToken stoppingToken, IBookingService bookingService,
            DateOnly today)
        {
            // Execute each task with its own retry logic
            await Task.WhenAll(
                RunWithRetry(
                    () => bookingService.CompleteApprovedBookingsAsync(today),
                    "CompleteApprovedBookings",
                    stoppingToken
                ),
                RunWithRetry(
                    () => bookingService.RejectOldPendingBookingsAsync(today),
                    "RejectOldPendingBookings", stoppingToken
                ),
                RunWithRetry(
                    () => bookingService.RejectOldPendingModificationRequestsAsync(today),
                    "RejectOldPendingModificationRequests",
                    stoppingToken
                ),
                RunWithRetry(
                    () => bookingService.RejectModificationRequestsForStartedBookingsAsync(today),
                    "RejectModificationRequestsForStartedBookings",
                    stoppingToken
                )
            );
        }

        // Define a helper to run a task with retries
        private async Task RunWithRetry(Func<Task> action, string taskName,
            CancellationToken stoppingToken, int maxRetries = 3)
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                if (stoppingToken.IsCancellationRequested)
                    return;

                try
                {
                    _logger.LogInformation("Starting {TaskName} (Attempt {Attempt})", taskName, attempt);
                    await action();
                    _logger.LogInformation("Completed {TaskName}", taskName);
                    return;
                }
                catch (Exception ex)
                {
                    if (attempt == maxRetries)
                    {
                        _logger.LogError(ex, "Failed {TaskName} after {MaxRetries} attempts.", 
                            taskName, maxRetries);
                       
                        return; 
                    }

                    _logger.LogWarning(ex, "Retry {Attempt}/{MaxRetries} for {TaskName}", 
                        attempt, maxRetries, taskName);

                    await Task.Delay(5000, stoppingToken);
                }
            }
        }
    }
}
