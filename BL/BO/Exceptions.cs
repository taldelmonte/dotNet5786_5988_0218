namespace BO;

// ==========================================================
// Wrapping Exceptions - Parallel to exceptions from DAL
// ==========================================================

// Exception thrown when an object does not exist (Parallel to DalDoesNotExistException)
[Serializable]
public class BlDoesNotExistException : Exception
{
    public BlDoesNotExistException(string? message) : base(message) { }
    public BlDoesNotExistException(string message, Exception innerException)
        : base(message, innerException) { }
}

// Exception thrown when an object already exists (Parallel to DalAlreadyExistsException)
[Serializable]
public class BlAlreadyExistsException : Exception
{
    public BlAlreadyExistsException(string? message) : base(message) { }
    public BlAlreadyExistsException(string message, Exception innerException)
        : base(message, innerException) { }
}

// Exception thrown when a null reference is encountered (Parallel to DalNullReferenceException)
[Serializable]
public class BlNullReferenceException : Exception
{
    public BlNullReferenceException(string? message) : base(message) { }
    public BlNullReferenceException(string message, Exception innerException)
        : base(message, innerException) { }
}

// Exception thrown for invalid data format (Parallel to DalFormatException)
[Serializable]
public class BlFormatException : Exception
{
    public BlFormatException(string? message) : base(message) { }
    public BlFormatException(string message, Exception innerException)
        : base(message, innerException) { }
}

// Exception thrown for invalid operation (Parallel to DalInvalidOperationException)
[Serializable]
public class BlInvalidOperationException : Exception
{
    public BlInvalidOperationException(string? message) : base(message) { }
    public BlInvalidOperationException(string message, Exception innerException)
        : base(message, innerException) { }
}

// Exception thrown when loading or creating an XML file fails (Parallel to DalXMLFileLoadCreateException)
[Serializable]
public class BlXMLFileLoadCreateException : Exception
{
    public BlXMLFileLoadCreateException(string? message) : base(message) { }
    public BlXMLFileLoadCreateException(string message, Exception innerException)
        : base(message, innerException) { }
}

// ==========================================================
// 2. Internal Logical Exceptions - Custom Business Logic Errors
// ==========================================================

// Exception for general data validation failures (Name, Phone, Email, etc.)
[Serializable]
public class BlValidationException : Exception
{
    public BlValidationException(string? message) : base(message) { }
}

// Specific exception for invalid ID checksum
[Serializable]
public class BlInvalidIdException : BlValidationException
{
    public BlInvalidIdException(string? message) : base(message) { }
}

// Specific exception for weak passwords
[Serializable]
public class BlWeakPasswordException : BlValidationException
{
    public BlWeakPasswordException(string? message) : base(message) { }
}

// Exception for permission/security issues (Admin only, wrong user, etc.)
[Serializable]
public class BlSecurityException : Exception
{
    public BlSecurityException(string? message) : base(message) { }
}

// Exception for authentication failures (Login failed)
[Serializable]
public class BlAuthenticationException : Exception
{
    public BlAuthenticationException(string? message) : base(message) { }
}

// Exception when an action violates business constraints (e.g. deleting a courier with active orders)
[Serializable]
public class BlConstraintViolationException : Exception
{
    public BlConstraintViolationException(string? message) : base(message) { }
}

// Exception for calculation errors (e.g. missing data for distance/time calculation)
[Serializable]
public class BlCalculationException : Exception
{
    public BlCalculationException(string? message) : base(message) { }
}

// Exception for critical data integrity issues (e.g. Delivery points to non-existent Courier)
[Serializable]
public class BlDataConsistencyException : Exception
{
    public BlDataConsistencyException(string? message) : base(message) { }
}