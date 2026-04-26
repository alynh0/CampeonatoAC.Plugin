using AssettoServer.Server.Plugin;
using Autofac;

namespace CampeonatoAC.Plugin;

public class CampeonatoModulo : AssettoServerModule<CampeonatoConfiguracao>
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<CampeonatoPlugin>().AsSelf().SingleInstance();
    }
}