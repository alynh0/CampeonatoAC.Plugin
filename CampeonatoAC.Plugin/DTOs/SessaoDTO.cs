namespace CampeonatoAC.Plugin.DTOs;

public record SessaoDto(
    Guid Id, 
    string Tipo, 
    DateTime ComecouEm
);