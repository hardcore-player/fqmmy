mergeInto(LibraryManager.library, {
  GunArmyWsConnect: function (urlPointer, receiverPointer) {
    var url = UTF8ToString(urlPointer);
    var receiver = UTF8ToString(receiverPointer);
    if (typeof tt === 'undefined' || !tt.connectSocket) {
      SendMessage(receiver, 'OnGunArmyWebSocketError', 'tt.connectSocket unavailable');
      return;
    }
    var socket = tt.connectSocket({ url: url });
    Module.gunArmySocket = socket;
    socket.onOpen(function () {
      if (Module.gunArmySocket === socket) SendMessage(receiver, 'OnGunArmyWebSocketOpen', '');
    });
    socket.onMessage(function (message) {
      if (Module.gunArmySocket === socket && typeof message.data === 'string')
        SendMessage(receiver, 'OnGunArmyWebSocketMessage', message.data);
    });
    socket.onError(function (error) {
      if (Module.gunArmySocket === socket)
        SendMessage(receiver, 'OnGunArmyWebSocketError', String(error.errMsg || 'connection error'));
    });
    socket.onClose(function (result) {
      if (Module.gunArmySocket === socket)
        SendMessage(receiver, 'OnGunArmyWebSocketClose', String(result.reason || 'closed'));
    });
  },
  GunArmyWsSend: function (jsonPointer) {
    if (Module.gunArmySocket) Module.gunArmySocket.send({ data: UTF8ToString(jsonPointer) });
  },
  GunArmyWsClose: function () {
    if (Module.gunArmySocket) Module.gunArmySocket.close({});
    Module.gunArmySocket = null;
  }
});
