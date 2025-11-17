namespace DO;

// Exception thrown when a requested DAL object does not exist
[Serializable]
public class DalDoesNotExistException : Exception
{
    public DalDoesNotExistException(string? message) : base(message) { }
}

// Exception thrown when trying to create an object that already exists
[Serializable]
public class DalAlreadyExistsException : Exception
{
    public DalAlreadyExistsException(string? message) : base(message) { }
}

// Exception thrown when a null reference is encountered in the DAL
[Serializable]
public class DalNullReferenceException : Exception
{
    public DalNullReferenceException(string? message) : base(message) { }
}

// Exception thrown when data format is invalid in the DAL
[Serializable]
public class DalFormatException : Exception
{
    public DalFormatException(string? message) : base(message) { }
}

// Exception thrown when an invalid operation occurs in the DAL
[Serializable]
public class DalInvalidOperationException : Exception
{
    public DalInvalidOperationException(string? message) : base(message) { }
}



// Exception thrown when loading or creating an XML file in the DAL fails
[Serializable]
public class DalXMLFileLoadCreateException : Exception
{
    public DalXMLFileLoadCreateException(string? message) : base(message) { }
}