using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace TypedIds.EfCore.Internal;

/// <summary>The EF Core options extension behind <c>UseTypedIds()</c>.</summary>
internal sealed class TypedIdOptionsExtension : IDbContextOptionsExtension
{
    private DbContextOptionsExtensionInfo? _info;

    public TypedIdOptionsExtension(TypedIdEfCoreOptions options)
    {
        Options = options.Clone();
    }

    public TypedIdEfCoreOptions Options { get; }

    public DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);

    public void ApplyServices(IServiceCollection services) => TypedIdServices.Register(services, Options);

    public void Validate(IDbContextOptions options)
    {
    }

    private sealed class ExtensionInfo : DbContextOptionsExtensionInfo
    {
        public ExtensionInfo(TypedIdOptionsExtension extension)
            : base(extension)
        {
        }

        private new TypedIdOptionsExtension Extension => (TypedIdOptionsExtension)base.Extension;

        public override bool IsDatabaseProvider => false;

        public override string LogFragment => "using TypedIds ";

        // The options change which services are registered, so different options need a different service provider.
        public override int GetServiceProviderHashCode()
            => ((int)Extension.Options.Storage * 397) ^ Extension.Options.GenerateKeys.GetHashCode();

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other)
            => other is ExtensionInfo info
                && info.Extension.Options.Storage == Extension.Options.Storage
                && info.Extension.Options.GenerateKeys == Extension.Options.GenerateKeys;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
        {
            debugInfo["TypedIds:Storage"] = Extension.Options.Storage.ToString();
            debugInfo["TypedIds:GenerateKeys"] = Extension.Options.GenerateKeys.ToString();
        }
    }
}
