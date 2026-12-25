using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public record PaymentRequest(
    [param: Required]
    [param: MinLength(1)]
    string Method,
    VisaModel? Model = null);