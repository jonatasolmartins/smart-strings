// SmartStrings - String templating helpers for C#
// https://github.com/jonatasolmartins/smart-strings
//
// Copyright (c) 2025 Jonatas Olziris Martins
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System;

#if NET6_0_OR_GREATER
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
#endif

namespace SmartStrings
{
#if NET6_0_OR_GREATER
    /// <summary>
    /// Registers SmartStrings in a dependency injection container.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers a singleton <see cref="ISmartFormatter"/>. The first registration wins.
        /// </summary>
        public static IServiceCollection AddSmartFormatter(
            this IServiceCollection services,
            Action<SmartFormatterOptions>? configure = null)
        {
            var options = new SmartFormatterOptions();
            configure?.Invoke(options);

            services.TryAddSingleton<ISmartFormatter>(new SmartFormatter(options.DefaultCulture));
            return services;
        }

        /// <summary>
        /// Registers a singleton <see cref="ISmartFormatter"/> reading <c>DefaultCulture</c> from configuration.
        /// The first registration wins.
        /// </summary>
        public static IServiceCollection AddSmartFormatter(
            this IServiceCollection services,
            IConfigurationSection configurationSection) =>
            services.AddSmartFormatter(options => configurationSection.Bind(options));
    }
#endif
}
