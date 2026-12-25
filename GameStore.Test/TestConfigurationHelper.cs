using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace GameStore.Test;

internal static class TestConfigurationHelper
{
    internal static IConfiguration BuildConfig()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["StubCustomerId"] = Guid.NewGuid().ToString(),
                ["PaymentMethods:Bank:ImageUrl"] = "bank.png",
                ["PaymentMethods:Bank:Title"] = "Bank",
                ["PaymentMethods:Bank:Description"] = "Bank desc",
                ["PaymentMethods:IBox:ImageUrl"] = "ibox.png",
                ["PaymentMethods:IBox:Title"] = "IBox",
                ["PaymentMethods:IBox:Description"] = "IBox desc",
                ["PaymentMethods:Visa:ImageUrl"] = "visa.png",
                ["PaymentMethods:Visa:Title"] = "Visa",
                ["PaymentMethods:Visa:Description"] = "Visa desc",
                ["PaymentMicroservice:IBoxEndpoint"] = "/ibox",
                ["PaymentMicroservice:VisaEndpoint"] = "/visa",
            })
            .Build();
    }
}