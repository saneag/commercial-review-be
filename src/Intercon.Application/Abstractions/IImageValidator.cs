using Microsoft.AspNetCore.Http;

namespace Intercon.Application.Abstractions;

public interface IImageValidator
{
    Task<bool> IsValidImageAsync(IFormFile file, CancellationToken cancellationToken);
}
