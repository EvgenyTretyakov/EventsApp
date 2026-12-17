namespace EventsWebApplication.Services
{
    public static class BlockingService
    {
        public static SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
    }
}
