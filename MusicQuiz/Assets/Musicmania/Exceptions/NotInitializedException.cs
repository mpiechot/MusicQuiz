#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;

namespace Musicmania.Exceptions
{
    /// <summary>
    ///     Exception thrown when an object is used before its <c>Initialize</c> method was called.
    /// </summary>
    [Serializable]
    public class NotInitializedException : Exception
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="NotInitializedException"/> class.
        /// </summary>
        /// <param name="filePath">The source file of the caller; supplied by the compiler.</param>
        /// <param name="callerMemberName">The member that was accessed too early; supplied by the compiler.</param>
        public NotInitializedException([CallerFilePath] string filePath = "", [CallerMemberName] string callerMemberName = "")
               : base($"The object '{callerMemberName}' of '{Path.GetFileName(filePath)}' was not yet initialized by calling a 'Initialize' function.")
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
        /// <exception cref="SerializeFieldNotAssignedException">Throws the exception if the given object is null.</exception>
        public static T ThrowIfNull<T>([NotNull] T? obj, [CallerFilePath] string filePath = "", [CallerMemberName] string callerMemberName = "")
            where T : class
        {
            if (obj == null)
            {
                throw new NotInitializedException(filePath, callerMemberName);
            }

            return obj;
        }
    }
}
