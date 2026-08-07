using System.ComponentModel;

namespace DocBites.Tests.Assembly
{
    /// <summary>
    /// A type kept out of the editor lists.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class HiddenClass
    { }

    /// <summary>
    /// A type with members of every browsable state.
    /// </summary>
    public class BrowsableClass
    {
        /// <summary>
        /// A member shown everywhere.
        /// </summary>
        public int Size { get; set; }

        /// <summary>
        /// A member shown only in the advanced view.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public int Capacity { get; set; }

        /// <summary>
        /// A member kept out of the editor lists.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public int Offset { get; set; }

        /// <summary>
        /// A member whose type is kept out of the editor lists.
        /// </summary>
        public HiddenClass Owner { get; set; }
    }
}
