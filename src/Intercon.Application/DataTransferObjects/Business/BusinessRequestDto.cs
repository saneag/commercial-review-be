namespace Intercon.Application.DataTransferObjects.Business;

public record BusinessRequestDto(
    BusinessDetailsDto Business,
    string OwnerName,
    string OwnerEmail,
    DateTime CreatedDate);
