// Puente entre el juego y la página que lo aloja (WebGLTemplates/Trazo/index.html), que es
// la que sabe mostrar el vídeo. Devuelve 1 si la página lo abrió.
mergeInto(LibraryManager.library, {
  TrazoOpenTrailer: function (languagePtr, receiverPtr, methodPtr) {
    var language = UTF8ToString(languagePtr);
    var receiver = UTF8ToString(receiverPtr);
    var method = UTF8ToString(methodPtr);
    if (typeof window.trazoOpenTrailer !== "function") {
      return 0;
    }
    try {
      return window.trazoOpenTrailer(language, receiver, method) ? 1 : 0;
    } catch (error) {
      console.error(error);
      return 0;
    }
  },
});
