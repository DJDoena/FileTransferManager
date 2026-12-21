using System;
using DoenaSoft.AbstractionLayer.UIServices;

namespace DoenaSoft.FileTransferManager;

public interface IMainWindowView
{
    /// <summary>
    /// May be called from a background thread; implementations have to marshal to the UI thread themselves.
    /// </summary>
    MessageResult ShowMessageBox(string message, string title, MessageButtons buttons, MessageIcon icon);
}