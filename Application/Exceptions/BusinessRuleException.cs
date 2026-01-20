using System;

namespace KvarteretBackend.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when a business rule is violated.
    ///
    /// Examples:
    /// - Email already exists
    /// - Cannot delete group with active members
    /// - Cannot assign role without signed contract
    ///
    /// Why: Clear, self-documenting exception name.
    /// When you see this exception, you know it's a business logic issue, not a technical error.
    /// </summary>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message)
        {
        }

        public BusinessRuleException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
