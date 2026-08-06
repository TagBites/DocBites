using System;

namespace DocBites.Nuget
{
    public enum NugetPackageErrorType
    {
        PackageNotFound,
        VersionNotFound,
        NoAssemblies,
        FeedUnavailable
    }

    public class NugetPackageException : Exception
    {
        public NugetPackageErrorType ErrorType { get; }

        public NugetPackageException(NugetPackageErrorType errorType, string message)
            : base(message)
        {
            ErrorType = errorType;
        }
        public NugetPackageException(NugetPackageErrorType errorType, string message, Exception innerException)
            : base(message, innerException)
        {
            ErrorType = errorType;
        }
    }
}
