namespace BrokerUi.External;

public sealed class NewUserBrokerMessage : BrokerMessage
{
    public string UserName { get; set; } = "";
}
