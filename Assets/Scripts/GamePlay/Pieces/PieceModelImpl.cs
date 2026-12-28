using System.Collections.Generic;
using System;
using UnityEngine;

public enum PieceType { None, Bow, Sword, Pegasus }
public enum Team { Blue, Red }

public class PieceModelImpl : IPieceModel
{
    public int Position { get; private set; }
    public Team Team { get; }
    public PieceType PieceType { get; set; }


    public bool IsSelected { get; set; }
    public bool IsAlive { get; private set; }
    public bool IsPromoted { get; set; }

    public IMoveStrategy MoveStrategy { get; private set; }
    private ISpecialAttack _specialAttack;
    private IBoardModel _boardModel;
    private int _originalPos;
    private PieceType _originalType;


    public event Action OnDeath;
    public event Action<int> OnMoved;
    public event Action OnChangeInto;
    public event Action OnReset;

    public PieceModelImpl(int pos, PieceType pieceType, Team team, IBoardModel model)
    {
        Position = pos;
        Team = team;
        _boardModel = model;
        PieceType = pieceType;

        _originalPos = Position;
        _originalType = PieceType;

        IsAlive = true;
        IsSelected = false;
        IsPromoted = false;

        SetMoveStrategy();
        SetSpecialAttack();
    }


    public List<Move> GetValidMoves() { return MoveStrategy.GetValidMoves(_boardModel, this); }
    public ISpecialAttack GetSpecialAttack() { return _specialAttack; }

    public bool IsSameTeam(Team team) { return Team == team; }

    public bool IsItPossibleToChange(int pos)
    {
        if (this is AAttackingPiece attacker && attacker.IsKing) { return false; }
        bool location;

        if (Team.Equals(Team.Blue) && pos > 109 && pos < 121)
        {
            location = true;
        }
        else if (Team.Equals(Team.Red) && pos >= 0 && pos < 11)
        {
            location = true;
        }
        else
        {
            location = false;
        }

        return IsPromoted == false && location;
    }

    public void SetPos(int tile)
    {
        Position = tile;
        OnMoved?.Invoke(tile);
        IsSelected = false;
    }

    public Move MakeMove(int tile)
    {
        foreach (Move move in GetValidMoves())
        {
            if (move.To == tile)
            {
                SetPos(tile);
                return move;
            }
        }

        return new MoveBuilder(new Move(-1000, -1000)).AddFlags(new List<MoveFlags>()).BuildMove();
    }

    public virtual void SetDead()
    {
        IsAlive = false;
        OnDeath?.Invoke();
    }

    public void SetPieceType(PieceType type)
    {
        if (this is AAttackingPiece attack)
        {
            if (!attack.IsKing)
            {
                PieceType = type;
                switch (PieceType)
                {
                    case PieceType.Bow:
                        attack.AttackerType = PieceType.Sword;
                        break;
                    case PieceType.Sword:
                        attack.AttackerType = PieceType.Pegasus;
                        break;
                    case PieceType.Pegasus:
                        attack.AttackerType = PieceType.Bow;
                        break;
                }


                attack.ChangeTarget(PieceType);
                SetMoveStrategy();
                SetSpecialAttack();
                OnChangeInto?.Invoke();
            }
        }
        else
        {
            PieceType = type;
            SetMoveStrategy();
            SetSpecialAttack();
            OnChangeInto?.Invoke();
        }
    }

    private void SetMoveStrategy()
    {
        MoveStrategy = null;

        switch (PieceType)
        {
            case PieceType.Bow:
                MoveStrategy = new Bow_Moves();
                break;
            case PieceType.Sword:
                MoveStrategy = new Sword_Moves();
                break;
            case PieceType.Pegasus:
                MoveStrategy = new Pegasus_Moves();
                break;
        }
    }

    private void SetSpecialAttack()
    {
        _specialAttack = null;

        switch (PieceType)
        {
            case PieceType.Bow:
                _specialAttack = new Bow_SpecialAttack();
                break;
        }
    }

    public void ChangeInto(PieceType changingInto)
    {
        if (!IsPromoted)
        {
            SetPieceType(changingInto);
            IsPromoted = true;
        }

    }

    public void Reset()
    {
        SetPos(_originalPos);
        SetPieceType(_originalType);
        IsPromoted = false;
        IsAlive = true;
        OnReset?.Invoke();
    }
}
