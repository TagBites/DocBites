namespace TagBites.Api.Tests.Assembly
{
    /// <summary>
    /// The base of the inherit documentation example.
    /// </summary>
    public abstract class InheritDocBase
    {
        /// <summary>
        /// Writes the given value.
        /// </summary>
        /// <param name="value">The value to write.</param>
        /// <remarks>The base does nothing with it.</remarks>
        public virtual void Write(int value) { }
    }

    /// <inheritdoc/>
    public class InheritDocClass : InheritDocBase
    {
        /// <inheritdoc/>
        public override void Write(int value) { }
    }
}
