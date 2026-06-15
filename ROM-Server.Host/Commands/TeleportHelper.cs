using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using Microsoft.Xna.Framework;

namespace ROMServer.Host.Commands;

internal static class TeleportHelper
{
    public static void MoveTo(ServerJoinedPlayerModel subject, ServerJoinedPlayerModel destination)
    {
        var pos = destination.CharacterModel.Character.Position;
        var worldId = destination.CharacterModel.Character.WorldId;
        MoveTo(subject, pos, worldId);
    }

    public static void MoveTo(ServerJoinedPlayerModel subject, Vector3 position, Guid worldId) =>
        PlayerServerManager.MovePlayerCharacter(subject, position, worldId, sendToPlayer: true);
}
