using AssettoServer.Server.Plugin;
using Autofac;
using Microsoft.Extensions.Hosting;

namespace CampeonatoAC.Plugin;

public class CampeonatoModulo : AssettoServerModule<PluginConfig>
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<CampeonatoPlugin>()
            .AsSelf()
            .As<IHostedService>()
            .AutoActivate()
            .SingleInstance();
    }
}