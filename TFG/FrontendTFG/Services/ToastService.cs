namespace FrontendTFG.Services
{
    public enum ToastType
    {
        Success,
        Error,
        Warning,
        Info
    }

    public class ToastMessage
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Message { get; set; } = string.Empty;
        public ToastType Type { get; set; }
        public int Duration { get; set; } = 3000;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public interface IToastService
    {
        event Action<ToastMessage>? OnShow;
        event Action<Guid>? OnHide;

        void Success(string message, int duration = 3000);
        void Error(string message, int duration = 5000);
        void Warning(string message, int duration = 4000);
        void Info(string message, int duration = 3000);
        void Hide(Guid id);
    }

    public class ToastService : IToastService
    {
        public event Action<ToastMessage>? OnShow;
        public event Action<Guid>? OnHide;

        public void Success(string message, int duration = 3000)
        {
            Show(message, ToastType.Success, duration);
        }

        public void Error(string message, int duration = 5000)
        {
            // Usar el mensaje del servidor si es descriptivo, sino mostrar genérico
            var displayMessage = !string.IsNullOrWhiteSpace(message) && message.Length > 5
                ? message 
                : "Error, intenta más tarde.";
            Show(displayMessage, ToastType.Error, duration);
        }

        public void Warning(string message, int duration = 4000)
        {
            Show(message, ToastType.Warning, duration);
        }

        public void Info(string message, int duration = 3000)
        {
            Show(message, ToastType.Info, duration);
        }

        public void Hide(Guid id)
        {
            OnHide?.Invoke(id);
        }

        private void Show(string message, ToastType type, int duration)
        {
            var toast = new ToastMessage
            {
                Message = message,
                Type = type,
                Duration = duration
            };

            OnShow?.Invoke(toast);
        }
    }
}