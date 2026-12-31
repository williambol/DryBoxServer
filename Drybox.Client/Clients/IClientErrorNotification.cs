namespace Drybox.Client.Clients;

public class ClientErrorEventArgs(Exception exception) : EventArgs
{
    public Exception Exception { get; } = exception;
}

public interface IClientErrorNotification
{
    public event EventHandler<ClientErrorEventArgs> ClientError;  
}