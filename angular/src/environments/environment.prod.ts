import { Environment } from '@abp/ng.core';

const baseUrl = 'http://localhost:4200';

const oAuthConfig = {
  issuer: 'https://localhost:44347/',
  redirectUri: baseUrl,
  clientId: 'AppTechCommerce_App',
  responseType: 'code',
  scope: 'offline_access AppTechCommerce',
  requireHttps: true,
};

export const environment = {
  production: true,
  application: {
    baseUrl,
    name: 'AppTechCommerce',
  },
  oAuthConfig,
  apis: {
    default: {
      url: 'https://localhost:44347',
      rootNamespace: 'AppTechCommerce',
    },
    AbpAccountPublic: {
      url: oAuthConfig.issuer,
      rootNamespace: 'AbpAccountPublic',
    },
  },
  remoteEnv: {
    url: '/getEnvConfig',
    mergeStrategy: 'deepmerge'
  }
} as Environment;
