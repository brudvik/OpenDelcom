namespace OpenDelcom;

/// <summary>
/// The base exception for every error raised by OpenDelcom.
/// </summary>
public class DelcomException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="DelcomException"/> class.</summary>
    public DelcomException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DelcomException"/> class with a message.</summary>
    /// <param name="message">A description of the error.</param>
    public DelcomException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DelcomException"/> class with a message and an inner exception.</summary>
    /// <param name="message">A description of the error.</param>
    /// <param name="innerException">The exception that caused this error.</param>
    public DelcomException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Thrown when no Delcom indicator matching the request is attached.
/// </summary>
public class DelcomDeviceNotFoundException : DelcomException
{
    /// <summary>Initializes a new instance of the <see cref="DelcomDeviceNotFoundException"/> class.</summary>
    public DelcomDeviceNotFoundException()
        : base("No Delcom USB indicator was found. Check that it is plugged in.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DelcomDeviceNotFoundException"/> class with a message.</summary>
    /// <param name="message">A description of the error.</param>
    public DelcomDeviceNotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DelcomDeviceNotFoundException"/> class with a message and an inner exception.</summary>
    /// <param name="message">A description of the error.</param>
    /// <param name="innerException">The exception that caused this error.</param>
    public DelcomDeviceNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Thrown when the operating system refuses access to the device.
/// </summary>
/// <remarks>
/// On Linux this usually means the hidraw node is owned by root. Install the udev rule
/// shipped in the repository (<c>udev/99-opendelcom.rules</c>) and re-plug the device.
/// </remarks>
public class DelcomAccessDeniedException : DelcomException
{
    /// <summary>Initializes a new instance of the <see cref="DelcomAccessDeniedException"/> class.</summary>
    public DelcomAccessDeniedException()
        : base("Access to the Delcom USB indicator was denied.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DelcomAccessDeniedException"/> class with a message.</summary>
    /// <param name="message">A description of the error.</param>
    public DelcomAccessDeniedException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DelcomAccessDeniedException"/> class with a message and an inner exception.</summary>
    /// <param name="message">A description of the error.</param>
    /// <param name="innerException">The exception that caused this error.</param>
    public DelcomAccessDeniedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
