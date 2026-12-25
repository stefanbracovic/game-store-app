namespace GameStore.Engine.DTO;

public record VisaModel(
    string Holder,
    string CardNumber,
    int MonthExpire,
    int YearExpire,
    int Cvv2);