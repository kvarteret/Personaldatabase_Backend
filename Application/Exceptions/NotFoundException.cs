using System;

namespace KvarteretBackend.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when a requested entity is not found.
    ///
    /// Examples:
    /// - Person with ID 123 not found
    /// - Group "Marketing" not found
    ///
    /// Why: Clear, self-documenting exception name.
    /// Controllers can catch this and return HTTP 404.
    /// </summary>
    public class NotFoundException : Exception
    {
        public string ResourceType { get; }
        public object Identifier { get; }

        public NotFoundException(string resourceType, object identifier)
            : base($"{resourceType} with identifier '{identifier}' was not found")
        {
            ResourceType = resourceType;
            Identifier = identifier;
        }

        public NotFoundException(string message) : base(message)
        {
        }

        public NotFoundException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
