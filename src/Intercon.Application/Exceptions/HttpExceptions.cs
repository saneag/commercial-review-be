namespace Intercon.Application.Exceptions;

public class ForbiddenException(string message) : BaseException(message);

public class ConflictException(string message) : BaseException(message);

public class AccountSuspendedException()
    : BaseException("Your account has been suspended. Contact an administrator for details.");

public class ServiceUnavailableException(string message) : BaseException(message);
