using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;

namespace TypedIds.EfCore.Internal;

/// <summary>
/// Gives each single-column typed ID primary key a client-side generator, so <c>db.Add(new User())</c> gets a new ID.
/// Runs when the model is finalised, after fluent configuration, so explicit settings win.
/// </summary>
internal sealed class TypedIdKeyConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            var key = entityType.FindPrimaryKey();
            if (key is null || key.Properties.Count != 1)
            {
                continue;
            }

            var property = key.Properties[0];

            // A key that is also a foreign key takes its value from the principal, not from a generator.
            if (property.IsForeignKey() || TypedIdMetadata.Find(property.ClrType) is not { } metadata)
            {
                continue;
            }

            // EF runs a generator whenever one is attached, even if the key says ValueGeneratedNever. So when the
            // model has said "never" in so many words, leave the property alone.
            if (property.ValueGenerated == ValueGenerated.Never
                && property.GetValueGeneratedConfigurationSource() is ConfigurationSource.Explicit or ConfigurationSource.DataAnnotation)
            {
                continue;
            }

            property.Builder.HasValueGenerator(typeof(TypedIdValueGenerator<>).MakeGenericType(metadata.IdType));
            property.Builder.ValueGenerated(ValueGenerated.OnAdd);
        }
    }
}

internal sealed class TypedIdConventionSetPlugin : IConventionSetPlugin
{
    private readonly TypedIdEfCoreOptions _options;

    public TypedIdConventionSetPlugin(TypedIdEfCoreOptions options)
    {
        _options = options;
    }

    public ConventionSet ModifyConventions(ConventionSet conventionSet)
    {
        if (_options.GenerateKeys)
        {
            conventionSet.ModelFinalizingConventions.Add(new TypedIdKeyConvention());
        }

        return conventionSet;
    }
}
