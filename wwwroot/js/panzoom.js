window.panzoom = {
    init: function (elementId, dotNetRef) {
        const container = document.getElementById(elementId);
        if (!container) return;

        const content = container.querySelector('.json-environment');
        if (!content) return;

        let scale = 1;
        let translateX = 0;
        let translateY = 0;
        let isDragging = false;
        let startX, startY;

        window.dotNetMainRef = dotNetRef;
        window.addEventListener('keydown', (e) => {
            const isInput = e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA' || e.target.tagName === 'SELECT';
            
            if (e.ctrlKey || e.metaKey) {
                const key = e.key.toLowerCase();
                if (key === 's') {
                    e.preventDefault();
                    if (window.dotNetMainRef) window.dotNetMainRef.invokeMethodAsync('HandleGlobalShortcut', 'Save');
                } else if (!isInput) {
                    if (key === 'c') {
                        e.preventDefault();
                        if (window.dotNetMainRef) window.dotNetMainRef.invokeMethodAsync('HandleGlobalShortcut', 'Copy');
                    } else if (key === 'v') {
                        e.preventDefault();
                        if (window.dotNetMainRef) window.dotNetMainRef.invokeMethodAsync('HandleGlobalShortcut', 'Paste');
                    } else if (key === 'd') {
                        e.preventDefault();
                        if (window.dotNetMainRef) window.dotNetMainRef.invokeMethodAsync('HandleGlobalShortcut', 'Delete');
                    }
                }
            }
        });

        let isBoxSelecting = false;
        let boxStartX = 0, boxStartY = 0;
        let selectionBox = document.createElement('div');
        selectionBox.style.cssText = 'position:fixed; border:1px solid rgba(0,122,204,0.8); background:rgba(0,122,204,0.2); pointer-events:none; z-index:9999; display:none;';
        document.body.appendChild(selectionBox);

        const updateTransform = () => {
            content.style.transform = `translate(${translateX}px, ${translateY}px) scale(${scale})`;
            content.style.transformOrigin = '0 0';
        };

        container.addEventListener('mousedown', (e) => {
            if (e.button === 0) {
                // Left click on background implies box selection
                if (!e.target.closest('.node-inner') && (e.target === container || e.target.classList.contains('json-environment') || e.target.closest('.tree-node'))) {
                    isBoxSelecting = true;
                    boxStartX = e.clientX;
                    boxStartY = e.clientY;
                    selectionBox.style.left = boxStartX + 'px';
                    selectionBox.style.top = boxStartY + 'px';
                    selectionBox.style.width = '0px';
                    selectionBox.style.height = '0px';
                    selectionBox.style.display = 'block';
                    e.preventDefault();
                }
            } else if (e.button === 2) {
                // Initiate drag on right-click
                if (e.target.closest('.node-inner')) {
                    return;
                }
                isDragging = true;
                container.style.cursor = 'grabbing';
                startX = e.clientX - translateX;
                startY = e.clientY - translateY;
                e.preventDefault();
            }
        });

        // Prevent default context menu from popping up
        container.addEventListener('contextmenu', (e) => {
            if (!e.target.closest('.node-handle') && e.target.tagName !== 'INPUT' && e.target.tagName !== 'SELECT') {
                e.preventDefault();
            }
        });

        window.addEventListener('mousemove', (e) => {
            if (isBoxSelecting) {
                const currentX = e.clientX;
                const currentY = e.clientY;
                const left = Math.min(boxStartX, currentX);
                const top = Math.min(boxStartY, currentY);
                const width = Math.abs(currentX - boxStartX);
                const height = Math.abs(currentY - boxStartY);
                selectionBox.style.left = left + 'px';
                selectionBox.style.top = top + 'px';
                selectionBox.style.width = width + 'px';
                selectionBox.style.height = height + 'px';
            } else if (isDragging) {
                translateX = e.clientX - startX;
                translateY = e.clientY - startY;
                updateTransform();
            }
        });

        window.addEventListener('mouseup', (e) => {
            if (isBoxSelecting) {
                isBoxSelecting = false;
                selectionBox.style.display = 'none';

                const boxRect = {
                    left: Math.min(boxStartX, e.clientX),
                    top: Math.min(boxStartY, e.clientY),
                    right: Math.max(boxStartX, e.clientX),
                    bottom: Math.max(boxStartY, e.clientY)
                };

                // Treat as ordinary click if moved less than 5px
                if (boxRect.right - boxRect.left < 5 && boxRect.bottom - boxRect.top < 5) {
                    if (dotNetRef) dotNetRef.invokeMethodAsync('SetMultiSelection', []);
                    return;
                }

                const nodeElements = container.querySelectorAll('.tree-node');
                const selectedIds = [];

                nodeElements.forEach(el => {
                    const id = el.getAttribute('data-node-id');
                    if (!id) return;
                    
                    const inner = el.querySelector(':scope > .node-content > .node-inner');
                    if (!inner) return;

                    const rect = inner.getBoundingClientRect();
                    const intersects = !(rect.right < boxRect.left || 
                                         rect.left > boxRect.right || 
                                         rect.bottom < boxRect.top || 
                                         rect.top > boxRect.bottom);
                    if (intersects) {
                        selectedIds.push(id);
                    }
                });

                if (dotNetRef) {
                    dotNetRef.invokeMethodAsync('SetMultiSelection', selectedIds);
                }
            }
            if (isDragging) {
                isDragging = false;
                container.style.cursor = 'default';
            }
        });

        container.addEventListener('wheel', (e) => {
            e.preventDefault();
            const rect = container.getBoundingClientRect();
            const zoomPointX = e.clientX - rect.left;
            const zoomPointY = e.clientY - rect.top;

            const delta = e.deltaY > 0 ? -0.1 : 0.1;
            const newScale = Math.max(0.2, Math.min(scale + delta, 3));
            
            const rx = (zoomPointX - translateX) / scale;
            const ry = (zoomPointY - translateY) / scale;
            
            translateX = zoomPointX - rx * newScale;
            translateY = zoomPointY - ry * newScale;
            scale = newScale;

            updateTransform();
        }, { passive: false });
        
        updateTransform();
    }
};
