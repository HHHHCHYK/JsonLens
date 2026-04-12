window.panzoom = {
    instances: new Map(),

    init: function (elementId, dotNetRef) {
        const container = document.getElementById(elementId);
        if (!container) return;

        const content = container.querySelector('.json-environment');
        if (!content) return;

        const existing = window.panzoom.instances.get(elementId);
        if (existing?.cleanup) {
            existing.cleanup();
        }

        let scale = 1;
        let translateX = 0;
        let translateY = 0;
        let isDragging = false;
        let startX = 0;
        let startY = 0;
        let rafId = 0;

        let isBoxSelecting = false;
        let boxStartX = 0;
        let boxStartY = 0;

        let potentialDragNodeId = null;
        let isNodeDragging = false;
        let nodeDragClone = null;
        let draggedNodeId = null;
        let lastSnapParentId = null;
        let lastSnapInsertBefore = null;

        const selectionBox = document.createElement('div');
        selectionBox.className = 'selection-box';
        selectionBox.style.display = 'none';
        document.body.appendChild(selectionBox);

        const scheduleTransform = () => {
            if (rafId) return;
            rafId = window.requestAnimationFrame(() => {
                content.style.transform = `translate3d(${translateX}px, ${translateY}px, 0) scale(${scale})`;
                content.style.transformOrigin = '0 0';
                rafId = 0;
            });
        };

        const animateTo = (nextX, nextY, nextScale = scale) => {
            content.style.transition = 'transform 220ms cubic-bezier(0.22, 1, 0.36, 1)';
            translateX = nextX;
            translateY = nextY;
            scale = nextScale;
            scheduleTransform();
            window.setTimeout(() => {
                content.style.transition = '';
            }, 240);
        };

        const centerNode = (nodeId) => {
            const node = container.querySelector(`[data-node-id="${nodeId}"] > .node-content`);
            if (!node) return;

            const containerRect = container.getBoundingClientRect();
            const nodeRect = node.getBoundingClientRect();
            const deltaX = containerRect.left + containerRect.width / 2 - (nodeRect.left + nodeRect.width / 2);
            const deltaY = containerRect.top + containerRect.height / 2 - (nodeRect.top + nodeRect.height / 2);
            animateTo(translateX + deltaX, translateY + deltaY, scale);
        };

        const resetView = () => {
            animateTo(40, 24, 1);
        };

        const isTextInput = (target) => {
            return target?.tagName === 'INPUT' || target?.tagName === 'TEXTAREA' || target?.tagName === 'SELECT';
        };

        const onKeyDown = (e) => {
            const isInput = isTextInput(e.target);
            const key = e.key.toLowerCase();

            if ((e.ctrlKey || e.metaKey) && key === 's') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Save');
                return;
            }

            if (isInput) {
                return;
            }

            if (e.ctrlKey || e.metaKey) {
                if (key === 'c') {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Copy');
                } else if (key === 'v') {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Paste');
                } else if (key === 'd') {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Delete');
                } else if (key === '0') {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'ResetView');
                } else if (key === 'e') {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Center');
                } else if (key === 'z' && !e.shiftKey) {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Undo');
                } else if (key === 'y' || (key === 'z' && e.shiftKey)) {
                    e.preventDefault();
                    dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Redo');
                }
                return;
            }

            if (key === 'tab') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', e.shiftKey ? 'Indent' : 'AddChild');
            } else if (key === 'enter') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'AddSibling');
            } else if (e.shiftKey && key === 'backspace') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Outdent');
            } else if (e.altKey && key === 'arrowleft') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Collapse');
            } else if (e.altKey && key === 'arrowright') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'Expand');
            } else if (e.altKey && key === 'arrowup') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'MoveUp');
            } else if (e.altKey && key === 'arrowdown') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'MoveDown');
            } else if (key === 'arrowup') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'NavigateUp');
            } else if (key === 'arrowdown') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'NavigateDown');
            } else if (key === 'arrowleft') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'NavigateLeft');
            } else if (key === 'arrowright') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'NavigateRight');
            } else if (key === ' ') {
                e.preventDefault();
                dotNetRef?.invokeMethodAsync('HandleGlobalShortcut', 'ToggleExpand');
            }
        };

        const onMouseDown = (e) => {
            if (e.button === 0) {
                const handle = e.target.closest('.node-handle');
                if (handle) {
                    const treeNode = handle.closest('.tree-node');
                    if (treeNode.parentElement.closest('.tree-node') === null) return;
                    potentialDragNodeId = treeNode.getAttribute('data-node-id');
                    startX = e.clientX;
                    startY = e.clientY;
                    return;
                }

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
                if (e.target.closest('.node-inner')) {
                    return;
                }
                isDragging = true;
                container.style.cursor = 'grabbing';
                startX = e.clientX - translateX;
                startY = e.clientY - translateY;
                e.preventDefault();
            }
        };

        const onContextMenu = (e) => {
            if (!e.target.closest('.node-handle') && e.target.tagName !== 'INPUT' && e.target.tagName !== 'SELECT') {
                e.preventDefault();
            }
        };

        const onMouseMove = (e) => {
            if (potentialDragNodeId) {
                const dx = e.clientX - startX;
                const dy = e.clientY - startY;
                if (Math.abs(dx) > 3 || Math.abs(dy) > 3) {
                    isNodeDragging = true;
                    draggedNodeId = potentialDragNodeId;
                    potentialDragNodeId = null;

                    const draggedEl = container.querySelector(`[data-node-id="${draggedNodeId}"]`);
                    if (draggedEl) {
                        nodeDragClone = draggedEl.cloneNode(true);
                        nodeDragClone.classList.add('drag-clone');
                        document.body.appendChild(nodeDragClone);
                        draggedEl.style.opacity = '0.15';
                    }
                }
            }

            if (isNodeDragging && nodeDragClone) {
                nodeDragClone.style.left = e.clientX + 18 + 'px';
                nodeDragClone.style.top = e.clientY + 18 + 'px';

                const py = e.clientY;
                const px = e.clientX;
                let bestParentId = null;
                let minXDiff = Infinity;
                const allNodes = container.querySelectorAll('.tree-node');

                allNodes.forEach(node => {
                    const id = node.getAttribute('data-node-id');
                    if (id === draggedNodeId || id === '__GHOST__') return;

                    const draggedEl = container.querySelector(`[data-node-id="${draggedNodeId}"]`);
                    if (draggedEl && draggedEl.contains(node)) return;

                    const rect = node.getBoundingClientRect();
                    if (py >= rect.top && py <= rect.bottom) {
                        const inner = node.querySelector(':scope > .node-content > .node-inner');
                        if (inner) {
                            const innerRect = inner.getBoundingClientRect();
                            const expectedChildX = innerRect.right + 40;
                            const diff = Math.abs(px - expectedChildX);
                            if (diff < minXDiff) {
                                minXDiff = diff;
                                bestParentId = id;
                            }
                        }
                    }
                });

                let insertBeforeId = null;
                if (bestParentId) {
                    const parentEl = container.querySelector(`[data-node-id="${bestParentId}"]`);
                    const childrenContainer = parentEl?.querySelector(':scope > .node-children');
                    const children = childrenContainer?.querySelectorAll(':scope > .tree-node') ?? [];
                    for (let i = 0; i < children.length; i++) {
                        const child = children[i];
                        const cid = child.getAttribute('data-node-id');
                        if (cid === draggedNodeId || cid === '__GHOST__') continue;

                        const cRect = child.getBoundingClientRect();
                        const cMidY = cRect.top + cRect.height / 2;
                        if (py < cMidY) {
                            insertBeforeId = cid;
                            break;
                        }
                    }
                }

                if (bestParentId && (bestParentId !== lastSnapParentId || insertBeforeId !== lastSnapInsertBefore)) {
                    lastSnapParentId = bestParentId;
                    lastSnapInsertBefore = insertBeforeId;
                    dotNetRef?.invokeMethodAsync('UpdateGhostNode', draggedNodeId, bestParentId, insertBeforeId);
                }
            } else if (isBoxSelecting) {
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
                scheduleTransform();
            }
        };

        const onMouseUp = (e) => {
            if (potentialDragNodeId) {
                potentialDragNodeId = null;
            }

            if (isNodeDragging) {
                isNodeDragging = false;
                if (nodeDragClone) {
                    document.body.removeChild(nodeDragClone);
                    nodeDragClone = null;
                }

                const draggedEl = container.querySelector(`[data-node-id="${draggedNodeId}"]`);
                if (draggedEl) draggedEl.style.opacity = '';

                if (lastSnapParentId) {
                    dotNetRef?.invokeMethodAsync('CompleteNodeDrag', draggedNodeId);
                } else {
                    dotNetRef?.invokeMethodAsync('CancelNodeDrag');
                }

                draggedNodeId = null;
                lastSnapParentId = null;
                lastSnapInsertBefore = null;
                container.style.cursor = 'default';
            }

            if (isBoxSelecting) {
                isBoxSelecting = false;
                selectionBox.style.display = 'none';

                const boxRect = {
                    left: Math.min(boxStartX, e.clientX),
                    top: Math.min(boxStartY, e.clientY),
                    right: Math.max(boxStartX, e.clientX),
                    bottom: Math.max(boxStartY, e.clientY)
                };

                if (boxRect.right - boxRect.left < 5 && boxRect.bottom - boxRect.top < 5) {
                    dotNetRef?.invokeMethodAsync('SetMultiSelection', []);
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
                    const intersects = !(rect.right < boxRect.left || rect.left > boxRect.right || rect.bottom < boxRect.top || rect.top > boxRect.bottom);
                    if (intersects) selectedIds.push(id);
                });

                dotNetRef?.invokeMethodAsync('SetMultiSelection', selectedIds);
            }

            if (isDragging) {
                isDragging = false;
                container.style.cursor = 'default';
            }
        };

        const onWheel = (e) => {
            e.preventDefault();
            const rect = container.getBoundingClientRect();
            const zoomPointX = e.clientX - rect.left;
            const zoomPointY = e.clientY - rect.top;

            const delta = e.deltaY > 0 ? -0.08 : 0.08;
            const newScale = Math.max(0.25, Math.min(scale + delta, 3));
            const rx = (zoomPointX - translateX) / scale;
            const ry = (zoomPointY - translateY) / scale;

            translateX = zoomPointX - rx * newScale;
            translateY = zoomPointY - ry * newScale;
            scale = newScale;
            scheduleTransform();
        };

        window.addEventListener('keydown', onKeyDown);
        container.addEventListener('mousedown', onMouseDown);
        container.addEventListener('contextmenu', onContextMenu);
        window.addEventListener('mousemove', onMouseMove);
        window.addEventListener('mouseup', onMouseUp);
        container.addEventListener('wheel', onWheel, { passive: false });

        resetView();

        window.panzoom.instances.set(elementId, {
            centerNode,
            resetView,
            cleanup: () => {
                window.removeEventListener('keydown', onKeyDown);
                container.removeEventListener('mousedown', onMouseDown);
                container.removeEventListener('contextmenu', onContextMenu);
                window.removeEventListener('mousemove', onMouseMove);
                window.removeEventListener('mouseup', onMouseUp);
                container.removeEventListener('wheel', onWheel);
                selectionBox.remove();
                if (rafId) {
                    window.cancelAnimationFrame(rafId);
                }
            }
        });
    },

    centerNode: function (elementId, nodeId) {
        window.panzoom.instances.get(elementId)?.centerNode(nodeId);
    },

    focusNodeEditor: function (elementId, nodeId) {
        const container = document.getElementById(elementId);
        const input = container?.querySelector(`[data-node-id="${nodeId}"] .node-key-input`);
        if (!input) return;

        window.requestAnimationFrame(() => {
            input.focus();
            if (typeof input.select === 'function') {
                input.select();
            }
        });
    },

    resetView: function (elementId) {
        window.panzoom.instances.get(elementId)?.resetView();
    }
};
