using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class BoardModelImpl : IBoardModel
{
    public bool _bluesTurn { get; private set; }
    private List<IPieceModel> _allPieces;
    private Dictionary<int, ITileModel> _allTiles;
    private List<AAttackingPiece> _kingList;
    private Dictionary<IPieceModel, PieceView> _piecesKey;

    private IPieceModel _selectedPiece;
    private PieceView _selectedPieceView;
    private CreateTiles _createTiles;

    public event Action<bool> OnChangeTurn;
    public List<PieceType> SpecialAttackers { get; } = new List<PieceType> { PieceType.Bow };

    public BoardModelImpl()
    {
        _createTiles = new CreateTiles();
        _allPieces = new CreatePieces(this).GetPieces();
        _allTiles = _createTiles.GetTiles();
        _piecesKey = new Dictionary<IPieceModel, PieceView>();
        _kingList = new List<AAttackingPiece>();
        _bluesTurn = true;
        _selectedPiece = null;
        _selectedPieceView = null;
    }

    public IPieceModel SelectPiece(int pos)
    {
        UnSelectPiece();

        foreach (IPieceModel pieceModel in _allPieces)
        {
            if (pieceModel.IsAlive)
            {
                if (pieceModel.Position == pos && ((_bluesTurn && pieceModel.IsSameTeam(Team.Blue))
                || (!_bluesTurn && pieceModel.IsSameTeam(Team.Red))))
                {
                    _selectedPiece = pieceModel;
                    _selectedPieceView = _piecesKey[_selectedPiece];
                    _selectedPiece.IsSelected = true;
                    SetTilesAsValidMoveTiles(_selectedPiece.GetValidMoves());
                    break;
                }
            }
        }

        return _selectedPiece;
    }

    public void UnSelectPiece()
    {
        UnHighlightAllTiles();
        if (_selectedPiece != null)
        {
            _selectedPiece.IsSelected = false;
        }
        _selectedPiece = null;
        _selectedPieceView = null;
    }

    public void SetPiecesDictionary(Dictionary<IPieceModel, PieceView> pk) { _piecesKey = pk; }
    public void SetTilesAsValidMoveTiles(List<Move> validMoveTiles)
    {
        UnHighlightAllTiles();
        for (int i = 0; i < validMoveTiles.Count; i++)
        {
            GetTileAt(validMoveTiles[i].To).SetValid(true);
        }
    }

    public void SetTilesAsValidSpecialAttackTiles(List<int> specialAttackTiles)
    {
        UnHighlightAllTiles();
        for (int i = 0; i < specialAttackTiles.Count; i++)
        {
            GetTileAt(specialAttackTiles[i]).SetSpecialAttackValid(true);
        }
    }


    public IPieceModel GetSelectedPiece() { return _selectedPiece; }
    public List<IPieceModel> GetAllPieces() { return _allPieces; }
    public IPieceModel GetPieceAt(int tileID)
    {
        return _allPieces.FirstOrDefault(piece => piece?.Position == tileID);
    }
    public ITileModel GetTileAt(int tileID)
    {
        return _allTiles[tileID];
    }

    public Dictionary<int, ITileModel> GetAllTiles() { return _allTiles; }
    public bool IsTileInside(int tileID) { return _allTiles.ContainsKey(tileID); }
    public bool IsBlueTurn() { return _bluesTurn; }
    public void AddPiece(IPieceModel piece) { _allPieces.Add(piece); }
    public void RemovePiece(IPieceModel piece) { _allPieces.Remove(piece); }

    public void ShowArrow()
    {
        if (_selectedPiece is AAttackingPiece attackingPiece)
        {
            attackingPiece.ShowArrow();
        }
    }

    public void ResetArrow()
    {
        if (_selectedPiece is AAttackingPiece attackingPiece)
        {
            attackingPiece.ResetArrow();
        }
    }

    public async Task<bool> TryMovePiece(int toTile)
    {
        bool moveSuccessful = await MovePiece(toTile);
        if (moveSuccessful)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public async Task<bool> MovePiece(int toTile)
    {
        if (_selectedPiece == null) return false;
        Move moveMade = _selectedPiece.MakeMove(toTile);

        if (moveMade.To == toTile)
        {
            ITileModel targetTile = GetTileAt(moveMade.To);
            GetTileAt(moveMade.From).EnterPiece(null);

            if (moveMade.Flags.Contains(MoveFlags.Capture))
            {
                IPieceModel capturedPiece = targetTile.Occupant;
                targetTile.EnterPiece(null);
                capturedPiece.SetDead();

                if (IsTargetAKing((AAttackingPiece)capturedPiece))
                {
                    GameState.OnGameWon?.Invoke(_selectedPiece.Team); // normal kill
                    return true;
                }
            }

            if (SpecialAttackers.Contains(_selectedPiece.PieceType)
            && _selectedPiece.GetSpecialAttack().IsSpecialAttackReady)
            {
                _selectedPiece?.GetSpecialAttack().CancelSpecialAttack(this);
            }

            targetTile.EnterPiece(_selectedPiece);

            if (moveMade.Flags.Contains(MoveFlags.Promotion))
            {
                UnHighlightAllTiles();
                await ChangingInto.Instance.ShowChangeOptions(_selectedPieceView);
            }

            SwitchTurn();
            return true;
        }
        else
        {
            return false;
        }
    }

    public void ShowSpecialAttackRange()
    {
        List<int> specialAttackRange = _selectedPiece.GetSpecialAttack()
                                                     .GetValidSpecialAttackRange(this, _selectedPiece);
        SetTilesAsValidSpecialAttackTiles(specialAttackRange);
        ((AAttackingPiece)_selectedPiece)?.CallShowArrow();
    }

    public void HideSpecialAttackRange()
    {
        _selectedPiece?.GetSpecialAttack().CancelSpecialAttack(this);
        ((AAttackingPiece)_selectedPiece)?.CallHideArrow();
    }

    public async Task<bool?> ExecuteSpecialAttack(int tileID)
    {
        if (_selectedPiece != null && SpecialAttackers.Contains(_selectedPiece.PieceType))
        {
            Team selectedPieceTeam = _selectedPiece.Team;
            bool? result = await _selectedPiece?.GetSpecialAttack()
                                .ExecuteSpecialAttack(this, _selectedPiece, tileID);

            if (result == true)
            {
                if (IsTargetAKing((AAttackingPiece)GetPieceAt(tileID)))
                {
                    GameState.OnGameWon?.Invoke(selectedPieceTeam); // special kill move
                    return true;
                }

                SwitchTurn();
            }
            else if (result == false || result == null)
            {
                UnHighlightAllTiles();
                _selectedPiece.GetSpecialAttack().CancelSpecialAttack(this);
            }

            return result;
        }

        return false;
    }

    public void UnHighlightAllTiles()
    {
        for (int i = 0; i < _allTiles.Count; i++)
        {
            ITileModel tile = GetTileAt(i);
            tile.SetValid(false);
        }
    }

    public void SwitchTurn()
    {
        if (GameState.StillPlaying())
        {
            UnSelectPiece();
            _bluesTurn = !_bluesTurn;
            KingCornered();
            ChangeBorder();
        }
    }

    public void KingCornered()
    {
        foreach (AAttackingPiece king in _kingList)
        {
            if (king.GetValidMoves().Count == 0)
            {
                if (king.Team == Team.Blue)
                {
                    GameState.OnGameWon?.Invoke(Team.Red);
                }
                else
                {
                    GameState.OnGameWon?.Invoke(Team.Blue);
                }
            }
        }
    }

    public void ChangeBorder()
    {
        OnChangeTurn?.Invoke(_bluesTurn);
    }

    public void ResetBoard()
    {
        _bluesTurn = true;
        UnSelectPiece();
        foreach (IPieceModel piece in _allPieces)
        {
            ITileModel tile = GetTileAt(piece.Position);
            tile.EnterPiece(null);

            piece.Reset();
            tile = GetTileAt(piece.Position);
            tile.EnterPiece(piece);
        }

        ResetTiles();
    }


    /// <summary>
    /// Resets the tiles on the board to their original state.
    /// </summary>
    private void ResetTiles()
    {
        for (int i = 0; i < _allTiles.Count; i++)
        {
            ITileModel tile = GetTileAt(i);
            if (tile.Occupant == null)
            {
                tile.EnterPiece(null);
                tile.SetValid(false);
            }

            if (tile.Type != TileType.Regular)
            {
                tile.ChangeType(TileType.Regular);
            }
        }

        _createTiles.ChangeToWater(_allTiles);
    }

    private bool IsTargetAKing(AAttackingPiece target)
    {
        int pieceType = 0;
        AAttackingPiece king = null;

        foreach (AAttackingPiece piece in _allPieces)
        {
            if (piece.Team == target.Team && piece.IsAlive == true && piece.PieceType == target.PieceType)
            {
                pieceType++;
                king = piece;
            }
        }

        if (pieceType == 1)
        {
            if (target != null && !_kingList.Contains(target))
            {
                king.BecomeKing();
                _kingList.Add(king);
            }
        }

        return pieceType == 0;
    }

}
