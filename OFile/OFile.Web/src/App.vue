<template>
  <n-layout style="height: 100vh">
    <n-layout-header class="header">
      <div class="header-content">
        <span class="header-icon">📁</span>
        <h1 class="header-title">OFile 文件传输助手</h1>
      </div>
    </n-layout-header>
    <n-layout-content class="content">
      <n-card class="main-card">
        <div class="card-header">
          <div class="upload-area">
            <n-upload
                action="/api/files"
                :show-file-list="false"
                @finish="handleUploadFinish"
                @error="handleUploadError"
            >
              <div class="upload-box">
                <span class="upload-icon">📤</span>
                <p>点击或拖拽文件到此处上传</p>
                <p class="upload-hint">支持任意格式文件</p>
              </div>
            </n-upload>
          </div>
        </div>

        <div class="file-list-header">
          <h2>文件列表</h2>
          <n-button type="primary" @click="refreshFiles">
            <span>🔄</span>
            刷新
          </n-button>
        </div>
        <n-data-table
            :data="files"
            :columns="columns"
            :pagination="false"
        >
        </n-data-table>
      </n-card>
    </n-layout-content>
  </n-layout>
</template>

<script setup>
import { ref, onMounted, h } from 'vue'
import {
  NLayout,
  NLayoutHeader,
  NLayoutContent,
  NCard,
  NUpload,
  NButton,
  NDataTable,
  useMessage
} from 'naive-ui'
import axios from 'axios'

const files = ref([])

const columns = [
  {
    title: '文件名',
    key: 'name',
    width: 300,
    render: (row) => row.name
  },
  {
    title: '大小',
    key: 'size',
    width: 120,
    render: (row) => formatSize(row.size)
  },
  {
    title: '修改时间',
    key: 'lastModified',
    width: 180,
    render: (row) => formatDate(row.lastModified)
  },
  {
    title: '操作',
    key: 'actions',
    width: 160,
    render: (row) => {
      return h('div', { style: { display: 'flex', gap: '8px' } }, [
        h('button', {
          onClick: () => downloadFile(row.name),
          style: {
            padding: '4px 12px',
            fontSize: '12px',
            backgroundColor: '#667eea',
            color: 'white',
            border: 'none',
            borderRadius: '4px',
            cursor: 'pointer'
          }
        }, '下载'),
        h('button', {
          onClick: () => deleteFile(row.name),
          style: {
            padding: '4px 12px',
            fontSize: '12px',
            backgroundColor: '#f56c6c',
            color: 'white',
            border: 'none',
            borderRadius: '4px',
            cursor: 'pointer'
          }
        }, '删除')
      ])
    }
  }
]

const fetchFiles = async() => {
  try {
    const response = await axios.get('/api/files')
    files.value = response.data
  } catch (error) {
    // message.error('获取文件列表失败')
  }
}

const handleUploadFinish = () => {
  // message.success('上传成功')
  fetchFiles()
}

const handleUploadError = () => {
  // message.error('上传失败')
}

const downloadFile = (fileName) => {
  window.open(`/api/files/download/${encodeURIComponent(fileName)}`, '_blank')
}

const deleteFile = async(fileName) => {
  try {
    await axios.delete(`/api/files/${encodeURIComponent(fileName)}`)
    // message.success('删除成功')
    fetchFiles()
  } catch (error) {
    // message.error('删除失败')
  }
}

const refreshFiles = () => {
  fetchFiles()
}

const formatSize = (bytes) => {
  if (bytes === 0) return '0 B'
  const k = 1024
  const sizes = ['B', 'KB', 'MB', 'GB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))
  return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i]
}

const formatDate = (dateStr) => {
  const date = new Date(dateStr)
  return date.toLocaleString('zh-CN')
}

onMounted(() => {
  fetchFiles()
})
</script>

<style>
* {
  margin: 0;
  padding: 0;
  box-sizing: border-box;
}

body {
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
}

.header {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  padding: 0 24px;
}

.header-content {
  display: flex;
  align-items: center;
  height: 64px;
}

.header-icon {
  font-size: 32px;
  margin-right: 12px;
}

.header-title {
  color: white;
  font-size: 20px;
  font-weight: 600;
}

.content {
  padding: 24px;
  background-color: #f5f5f5;
}

.main-card {
  max-width: 1200px;
  margin: 0 auto;
}

.card-header {
  margin-bottom: 24px;
}

.upload-area {
  width: 100%;
}

.upload-box {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 48px;
  border: 2px dashed #d9d9d9;
  border-radius: 12px;
  transition: all 0.3s;
}

.upload-box:hover {
  border-color: #667eea;
  background-color: #f0f5ff;
}

.upload-icon {
  font-size: 48px;
  margin-bottom: 16px;
}

.upload-box p {
  color: #666;
  font-size: 16px;
}

.upload-hint {
  font-size: 12px;
  color: #999;
  margin-top: 8px !important;
}

.file-list-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
}

.file-list-header h2 {
  font-size: 18px;
  font-weight: 600;
  color: #333;
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 64px;
}

.empty-icon {
  font-size: 64px;
  margin-bottom: 16px;
}

.empty-state p {
  color: #999;
}

.file-table {
  margin-top: 8px;
}
</style>
