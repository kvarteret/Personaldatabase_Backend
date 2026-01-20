using System;

namespace KvarteretBackend.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when trying to create an entity that already exists.
    ///
    /// Examples:
    /// - Email already registered
    /// - Group name already taken
    /// - Duplicate course enrollment
    ///
    /// Why: Clear, self-documenting exception name.
    /// Controllers can catch this and return HTTP 409 Conflict.
    /// </summary>
    public class DuplicateException : Exception
    {
        public string ResourceType { get; }
        public string ConflictingValue { get; }

        public DuplicateException(string resourceType, string conflictingValue)
            : base($"{resourceType} with value '{conflictingValue}' already exists")
        {
            ResourceType = resourceType;
            ConflictingValue = conflictingValue;
        }

        public DuplicateException(string message) : base(message)
        {
        }

        public DuplicateException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
