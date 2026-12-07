using Intercon.Application.DataTransferObjects.Business;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;

namespace Intercon.Application.Abstractions;

public interface IBusinessRepository
{
    Task<Business?> GetBusinessByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Business>> GetBusinessesByUserIdAsync(int userId, CancellationToken cancellationToken);
    Task<PaginatedList<Business>> GetPaginatedByUserAsync(int userId, UserBusinessParameters parameters, CancellationToken cancellationToken);
    Task<IEnumerable<Business>> GetAllBusinessesAsync(CancellationToken cancellationToken);
    Task<PaginatedList<Business>> GetPaginatedBusinessesAsync(BusinessParameters parameters, CancellationToken cancellationToken);
    Task<PaginatedList<Business>> GetPendingBusinessesAsync(PendingBusinessParameters parameters, CancellationToken cancellationToken);
    Task SetBusinessStatusAsync(int id, BusinessStatus status, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> DeleteBusinessAsync(int id, CancellationToken cancellationToken);
    Task<int> CreateBusinessAsync(Business newBusiness, CancellationToken cancellationToken);
    Task<Business?> UpdateBusinessAsync(int id, EditBusinessRequest newBusinessData, int? logoId, CancellationToken cancellationToken);
    Task<bool> BusinessExistsAsync(int id, CancellationToken cancellationToken);
    Task<int?> GetBusinessLogoIdAsync(int businessId, CancellationToken cancellationToken);
    Task<bool> UserOwnsBusinessAsync(int userId, int businessId, CancellationToken cancellationToken);
}
