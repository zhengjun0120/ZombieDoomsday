// @trace DR-23
namespace ZombieDoomsday.Config
{
    using System;

    /// <summary>Raised during config load when validation fails; message names the conflicting assets.</summary>
    public sealed class ConfigValidationException : Exception
    {
        public ConfigValidationException(string message) : base(message)
        {
        }
    }
}
