namespace Claims.Api.Services;

public class ClaimNotFoundException(string message) : Exception(message);

public class ClaimForbiddenException(string message) : Exception(message);

public class ClaimRuleViolationException(string message) : Exception(message);
