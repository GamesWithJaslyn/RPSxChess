using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class ChangingInto : MonoBehaviour
{
    [SerializeField] private GameObject _obj;
    [SerializeField] private List<Button> _buttons;
    private PieceView _currentPiece;
    private TaskCompletionSource<bool> _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static ChangingInto _instance;

    public static ChangingInto Instance
    {
        get
        {
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void Start()
    {
        _buttons[0].onClick.AddListener(BowClicked);
        _buttons[1].onClick.AddListener(SwordClicked);
        _buttons[2].onClick.AddListener(PegasusClicked);
        AreButtonsActive(false);
    }

    public async Task ShowChangeOptions(PieceView view)
    {
        _tcs = new TaskCompletionSource<bool>(); // creating a new task every time this function is called

        GameState.SetState(GamePhase.CHANGINGTYPE);
        _currentPiece = view;
        AreButtonsActive(true);

        await _tcs.Task;
    }

    public void BowClicked()
    {
        _currentPiece.Model.ChangeInto(PieceType.Bow);
        ResetButton();
    }

    public void SwordClicked()
    {
        _currentPiece.Model.ChangeInto(PieceType.Sword);
        ResetButton();
    }

    public void PegasusClicked()
    {
        _currentPiece.Model.ChangeInto(PieceType.Pegasus);
        ResetButton();
    }


    public void ResetButton()
    {
        AreButtonsActive(false);
        GameState.SetState(GamePhase.PLAYING);
        _tcs?.TrySetResult(true); // the ? is in case ResetButton() is called before a button is pressed
    }

    public void AreButtonsActive(bool value) { _obj.SetActive(value); }

    private void OnDestroy()
    {
        _tcs?.TrySetCanceled(); // to prevent memory leaks
    }
}
