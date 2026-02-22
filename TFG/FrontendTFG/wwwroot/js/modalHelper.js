window.modalHelper = {
    hide: (modalId) => {
        const modalEl = document.getElementById(modalId);
        if (!modalEl) return;
        const modal = bootstrap.Modal.getInstance(modalEl);
        if (modal) modal.hide();
    },

    show: (modalId) => {
        const modalEl = document.getElementById(modalId);
        if (!modalEl) return;
        let modal = bootstrap.Modal.getInstance(modalEl);
        if (!modal) {
            modal = new bootstrap.Modal(modalEl);
        }
        modal.show();
    },

    showNested: (currentModalId, targetModalId) => {
        const alreadyOpen = document.querySelector('.modal.show');

        if (alreadyOpen) {
            const openModal = bootstrap.Modal.getInstance(alreadyOpen);
            if (openModal) {
                openModal.hide();
            }
        }

        setTimeout(() => {
            const targetModalEl = document.getElementById(targetModalId);
            if (targetModalEl) {
                let targetModal = bootstrap.Modal.getInstance(targetModalEl);
                if (!targetModal) {
                    targetModal = new bootstrap.Modal(targetModalEl);
                }
                targetModal.show();
            }
        }, 400);
    },

    enableNavigationProtection: () => {
        window.formBuilderBeforeUnload = function(e) {
            e.preventDefault();
            e.returnValue = '';
            return '';
        };
        window.addEventListener('beforeunload', window.formBuilderBeforeUnload);
    },

    disableNavigationProtection: () => {
        if (window.formBuilderBeforeUnload) {
            window.removeEventListener('beforeunload', window.formBuilderBeforeUnload);
            delete window.formBuilderBeforeUnload;
        }
    },

    goBack: (fallbackUrl) => {
        if (window.history.length > 1) {
            window.history.back();
        } else if (fallbackUrl) {
            window.location.href = fallbackUrl;
        }
    },

    cleanup: () => {
        document.querySelectorAll('.modal-backdrop').forEach(e => e.remove());
        document.querySelectorAll('.modal.show').forEach(modal => {
            const instance = bootstrap.Modal.getInstance(modal);
            if (instance) instance.hide();
        });
        document.body.classList.remove('modal-open');
        document.body.style.overflow = '';
        document.body.style.paddingRight = '';
    },

    openFileInNewTab: (base64Data, mimeType, fileName) => {
        try {
            const byteCharacters = atob(base64Data);
            const byteNumbers = new Array(byteCharacters.length);
            for (let i = 0; i < byteCharacters.length; i++) {
                byteNumbers[i] = byteCharacters.charCodeAt(i);
            }
            const byteArray = new Uint8Array(byteNumbers);
            const blob = new Blob([byteArray], { type: mimeType });
            const url = URL.createObjectURL(blob);
            window.open(url, '_blank');
            
            // Limpiar el URL después de un tiempo
            setTimeout(() => URL.revokeObjectURL(url), 60000);
        } catch (error) {
            console.error('Error al abrir archivo:', error);
        }
    },

    downloadFile: (base64Data, fileName) => {
        try {
            const byteCharacters = atob(base64Data);
            const byteNumbers = new Array(byteCharacters.length);
            for (let i = 0; i < byteCharacters.length; i++) {
                byteNumbers[i] = byteCharacters.charCodeAt(i);
            }
            const byteArray = new Uint8Array(byteNumbers);
            const blob = new Blob([byteArray]);
            
            const link = document.createElement('a');
            link.href = URL.createObjectURL(blob);
            link.download = fileName;
            document.body.appendChild(link);
            link.click();
            document.body.removeChild(link);
            
            // Limpiar el URL después de un tiempo
            setTimeout(() => URL.revokeObjectURL(link.href), 60000);
        } catch (error) {
            console.error('Error al descargar archivo:', error);
        }
    }
};