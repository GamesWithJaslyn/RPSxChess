using System.Collections.Generic;
using Mono.CSharp;
using UnityEngine;

// enum BoardEdge { Top, Bottom, Left, Right }

/// <summary>
/// The Abstract class for moves.
/// Adds a Move to the list if the tile is a possible move, 
/// if the tile is enterable, piece can capture, and/or can promote itself.
/// </summary>
public abstract class AMoves : IMoveStrategy
{
    public abstract List<int> GetMoveTiles(int piecePos);
    public List<Move> GetValidMoves(IBoardModel board, IPieceModel piece)
    {
        List<int> possibleMoves = GetMoveTiles(piece.Position);
        List<Move> moves = new List<Move>();

        foreach (int targetTile in possibleMoves)
        {
            // if tile is not inside this board (out of bounds)
            if (!board.IsTileInside(targetTile)) { continue; }

            // if the current piece is a king and on an enemy tile/special attack range
            if ((piece is AAttackingPiece attackingPiece) &&
                OnEnemyTileAsKing(board, attackingPiece, targetTile)) { continue; }

            // if tile is not enterable
            ITileModel tile = board.GetTileAt(targetTile);
            if (!tile.Rule.CanEnter(tile, piece)) { continue; }

            IPieceModel targetPiece = tile.Occupant;
            if (targetPiece == null || targetPiece.IsAlive == false)
            {
                EmptyTile(piece, targetTile, moves);
                continue;
            }
            else if (targetPiece.Team != piece.Team && targetPiece.IsAlive)
            {
                if (piece is AAttackingPiece attacking)
                {
                    TargetOnTile(targetPiece, attacking, targetTile, moves);
                    continue;
                }
            }


        }

        return moves;
    }

    private void TargetOnTile(IPieceModel targetPiece, AAttackingPiece attacking,
        int targetTile, List<Move> moves)
    {
        if (targetPiece.PieceType == attacking.TargetType
                    && attacking.IsItPossibleToChange(targetTile))
        {
            moves.Add(CreateMove(attacking.Position, targetTile,
            new List<MoveFlags> { MoveFlags.Capture, MoveFlags.Promotion }));
        }
        else if (targetPiece.PieceType == attacking.TargetType)
        {
            moves.Add(CreateMove(attacking.Position, targetTile,
            new List<MoveFlags> { MoveFlags.Capture }));
        }
    }

    private void EmptyTile(IPieceModel piece, int targetTile, List<Move> moves)
    {
        if (piece.IsItPossibleToChange(targetTile))
        {
            moves.Add(CreateMove(piece.Position, targetTile,
            new List<MoveFlags> { MoveFlags.Promotion }));
        }
        else
        {
            moves.Add(CreateMove(piece.Position, targetTile,
             new List<MoveFlags>() { MoveFlags.None }));
        }
    }

    private bool OnEnemyTileAsKing(IBoardModel board, AAttackingPiece thisPiece, int targetTile)
    {
        if (!thisPiece.IsKing || !thisPiece.IsAlive) { return false; }

        foreach (IPieceModel enemy in board.GetAllPieces())
        {
            if (!enemy.IsAlive || enemy.Team == thisPiece.Team || enemy.PieceType != thisPiece.AttackerType)
            {
                continue;
            }

            foreach (int enemyTileTarget in enemy.MoveStrategy.GetMoveTiles(enemy.Position))
            {
                if (board.IsTileInside(enemyTileTarget) && enemyTileTarget == targetTile) { return true; }
            }

            if (board.SpecialAttackers.Contains(enemy.PieceType))
            {
                foreach (int enemyTileTarget in enemy.GetSpecialAttack().GetSpecialAttackRange(board, enemy))
                {
                    if (board.IsTileInside(enemyTileTarget) && enemyTileTarget == targetTile)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private Move CreateMove(int from, int to, List<MoveFlags> flags)
    {
        return new MoveBuilder(new Move(from, to)).AddFlags(flags).BuildMove();
    }

}