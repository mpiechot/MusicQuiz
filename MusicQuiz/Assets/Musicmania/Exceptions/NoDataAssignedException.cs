#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;

namespace Musicmania.Exceptions
{
    /// <summary>
    ///     Exception thrown when data is read before it was assigned through an <c>AssignData</c> method.
    /// </summary>
    [Serializable]
    public class NoDataAssignedException : Exception
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="NoDataAssignedException"/> class.
        /// </summary>
        /// <param name="filePath">The source file of the caller; supplied by the compiler.</param>
        /// <param name="callerMemberName">The member that was accessed too early; supplied by the compiler.</param>
        public NoDataAssignedException([CallerFilePath] string filePath = "", [CallerMemberName] string callerMemberName = "")
               : base($"The data '{callerMemberName}' of '{Path.GetFileName(filePath)}' was not yet assigned by calling a 'AssignData' function.")
        {
        }

        /// <summary>
        ///     Checks if the object is null and throws an exception if it is.
        /// </summary>
        /// <typeparam name="T">The type of the object to check.</typeparam>
        /// <param name="obj">The object to check.</param>
        /// <param name="filePath">The filepath of the objects class.</param>
        /// <param name="callerMemberName">The caller name of the object to check.</param>
        /// <returns>The non-nullable object if the given object is not null.</returns>
        /// <exception cref="NoDataAssignedException">Throws the exception if the given object is null.</exception>
        public static T ThrowIfNull<T>([NotNull] T? obj, [CallerFilePath] string filePath = "", [CallerMemberName] string callerMemberName = "")
            where T : class
        {
            if (obj == null)
            {
                throw new NoDataAssignedException(filePath, callerMemberName);
            }

            return obj;
        }
    }
}
