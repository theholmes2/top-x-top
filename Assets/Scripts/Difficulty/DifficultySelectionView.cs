using System;
using System.Collections.Generic;
using R3;
using TMPro;
using UnityEngine;

namespace TopXTop.Difficulty
{
    /// <summary>우측 상단 난이도 드롭다운과 확정 버튼을 전투 Scope의 ViewModel에 연결합니다.</summary>
    public sealed class DifficultySelectionView : MonoBehaviour
    {
        /// <summary>난이도 목록을 한 항목씩 선택하는 세로 스크롤 드롭다운입니다.</summary>
        [SerializeField]
        private TMP_Dropdown difficultyDropdown;

        /// <summary>목록에서 선택한 난이도로 전환을 요청하는 버튼입니다.</summary>
        [SerializeField]
        private UnityEngine.UI.Button confirmButton;

        private DifficultySelectionViewModel viewModel;
        private IDisposable subscription;

        /// <summary>난이도 선택에 쓸 드롭다운·세로 스크롤 템플릿·확정 버튼을 확인합니다.</summary>
        public void ValidateReferences()
        {
            if (difficultyDropdown == null || confirmButton == null || difficultyDropdown.template == null)
            {
                throw new InvalidOperationException($"'{name}'에 난이도 드롭다운, 템플릿, 확정 버튼을 연결해야 합니다.");
            }

            var scroll = difficultyDropdown.template.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
            if (scroll == null || scroll.content == null || !scroll.vertical || difficultyDropdown.MultiSelect)
            {
                throw new InvalidOperationException($"'{name}'의 드롭다운에 단일 선택 및 세로 스크롤 Content가 필요합니다.");
            }
        }

        /// <summary>확정 버튼과 선택 이벤트를 연결하고 최신 적용값과 선택값을 즉시 표시합니다.</summary>
        public void Bind(DifficultySelectionViewModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            ValidateReferences();
            Unbind();
            viewModel = model;
            var labels = new List<string>(model.DifficultyIds.Count);
            foreach (int id in model.DifficultyIds)
            {
                labels.Add(id == DifficultySelectionViewModel.HomeId ? "집" : $"난이도 {id}");
            }

            difficultyDropdown.ClearOptions();
            difficultyDropdown.AddOptions(labels);
            difficultyDropdown.onValueChanged.AddListener(OnSelectionChanged);
            confirmButton.onClick.AddListener(viewModel.Confirm);
            subscription = viewModel.Values.Subscribe(Render);
        }

        private void OnSelectionChanged(int index)
        {
            if (viewModel != null && index >= 0 && index < viewModel.DifficultyIds.Count)
            {
                viewModel.Select(viewModel.DifficultyIds[index]);
            }
        }

        private void Render((int Applied, int Selected, bool Busy) state)
        {
            for (int i = 0; i < viewModel.DifficultyIds.Count; i++)
            {
                if (viewModel.DifficultyIds[i] == state.Selected)
                {
                    difficultyDropdown.SetValueWithoutNotify(i);
                    break;
                }
            }

            if (state.Busy && difficultyDropdown.IsExpanded)
            {
                difficultyDropdown.Hide();
            }

            difficultyDropdown.interactable = !state.Busy;
            confirmButton.interactable = !state.Busy && state.Applied != state.Selected;
        }

        /// <summary>전투 Scope나 View 수명이 끝날 때 구독과 이 View가 등록한 입력 이벤트를 해제합니다.</summary>
        public void Unbind()
        {
            subscription?.Dispose();
            subscription = null;
            if (viewModel == null)
            {
                return;
            }

            if (difficultyDropdown != null)
            {
                difficultyDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
                difficultyDropdown.interactable = false;
                if (difficultyDropdown.IsExpanded)
                {
                    difficultyDropdown.Hide();
                }
            }

            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveListener(viewModel.Confirm);
                confirmButton.interactable = false;
            }

            viewModel = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
