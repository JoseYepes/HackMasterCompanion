// Abre un <dialog> como modal: el foco no sale de él y Escape lo cierra (F032).
export function open(dialog) {
  if (!dialog.open) {
    dialog.showModal();
  }
}

// Cerrarlo antes de quitarlo devuelve el foco a donde estaba.
export function close(dialog) {
  dialog.close();
}
