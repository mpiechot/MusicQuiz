#nullable enable

using System;

namespace Musicmania.ResourceManagement
{
    /// <summary>Represents a cached resource that its owner can release.</summary>
    public interface IResourceHandle : IDisposable
    {
    }
}
